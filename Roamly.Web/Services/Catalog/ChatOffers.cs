using System.Data;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Roamly.Web.Data;
using Roamly.Web.Data.Entities;
using Roamly.Web.Services.Agreements;
using Roamly.Web.Services.Hosting;
using Roamly.Web.Services.Payments;

namespace Roamly.Web.Services.Catalog;

/// <summary>Private offers as they appear between the messages of a chat, for a service or for a package.</summary>
public sealed class ChatOffers(RoamlyDbContext db, SupplierCatalogService catalog, PackageChangeService packages,
    BookingAllocationService allocations)
{
    /// <param name="State">Open, Booked, Expired or Replaced.</param>
    /// <param name="Reserve">Where the traveler's button posts while the offer is open.</param>
    public sealed record Card(Guid Id, DateTime CreatedUtc, string Title, string? TitleArabic, DateOnly Start, DateOnly? End, short Party,
        long TotalMinor, byte Digits, string Currency, IReadOnlyList<(string Label, string Text)> Included, DateTime? ExpiresUtc,
        string State, Guid? BookingId, string Reserve);

    /// <summary>What the supplier may offer on the service of one chat. A hosted meal keeps the date and group the host agreed to.</summary>
    public sealed record Form(Guid ConversationId, Guid Traveler, string TravelerName, SupplierCatalogService.CatalogItem Service,
        DateOnly? FixedDate, short? FixedParty, long LowestMinor);

    private static DateOnly Today => BookingDesk.Today;

    public async Task<List<Card>> ForAsync(Guid conversation, CancellationToken ct)
    {
        var now = DateTime.UtcNow;
        var about = await db.Conversations.AsNoTracking().Where(row => row.ConversationId == conversation)
            .Select(row => new { row.ConversationKind, Title = row.Service != null ? row.Service.Title : row.Package!.Title,
                TitleArabic = row.Service != null ? row.Service.TitleArabic : row.Package!.TitleArabic }).SingleOrDefaultAsync(ct);
        if (about?.ConversationKind == "PackageInquiry")
            return (await packages.OffersAsync(conversation, ct)).Where(offer => offer.Terms is not null).Select(offer =>
            {
                var terms = offer.Terms!;
                var included = new List<(string, string)> { ("Pickup point", terms.Pickup), ("Transport", terms.Transport) };
                if (terms.Hotel.Length > 0) included.Add(("Accommodation", terms.Hotel));
                included.Add(("Program", terms.Itinerary));
                var state = offer.BookingId is not null ? "Booked" : offer.Status == "Withdrawn" ? "Replaced"
                    : offer.ExpiresUtc <= now ? "Expired" : "Open";
                return new Card(offer.Id, offer.CreatedUtc, about.Title, about.TitleArabic, terms.Start, terms.End, offer.PartySize,
                    offer.TotalMinor, offer.Digits, offer.Currency, included, offer.ExpiresUtc, state, offer.BookingId,
                    $"/package-changes/{conversation}/{(offer.Status == "Offered" ? "accept" : "book")}");
            }).ToList();
        if (about?.ConversationKind != "ServiceInquiry") return [];
        var rows = await db.ServiceOffers.AsNoTracking().Where(row => row.ConversationId == conversation).Select(row => new
        {
            row,
            Booking = db.Bookings.Where(booking => booking.BookingId == row.BookingId && (booking.Status == "Confirmed" ||
                (booking.Status == "PendingPayment" && booking.PaymentExpiresUtc > now))).Select(booking => (Guid?)booking.BookingId).FirstOrDefault()
        }).ToListAsync(ct);
        return rows.Select(item => new Card(item.row.Id, item.row.CreatedUtc, about.Title, about.TitleArabic, item.row.ServiceDate, null,
            item.row.PartySize, item.row.TotalMinor, 3, "JOD", [("What you get", item.row.Note)], item.row.ExpiresUtc,
            item.Booking is not null ? "Booked" : item.row.Withdrawn ? "Replaced" : item.row.ExpiresUtc <= now ? "Expired" : "Open",
            item.Booking, $"/offers/{item.row.Id}/reserve")).ToList();
    }

    public async Task<Form?> FormAsync(Guid supplier, Guid conversation, CancellationToken ct)
    {
        var chat = await ConversationAccess.For(db, supplier, "Supplier").AsNoTracking()
            .Where(row => row.ConversationId == conversation && row.Conversation.ConversationKind == "ServiceInquiry" &&
                row.Conversation.Service!.SupplierId == supplier)
            .Select(row => new { ServiceId = row.Conversation.ServiceId!.Value, Traveler = row.Conversation.ConversationParticipants
                .Where(other => other.AccountId != supplier).Select(other => new { other.AccountId, other.Account.DisplayName }).First() })
            .SingleOrDefaultAsync(ct);
        if (chat is null || (await catalog.PublicAsync(ct)).FirstOrDefault(row => row.Id == chat.ServiceId) is not { Capacity: > 0 } service) return null;
        var host = await db.HostingRequests.AsNoTracking().Where(row => row.ServiceId == chat.ServiceId && row.Status == "Accepted")
            .Select(row => new { row.PartySize, row.FeeMinor }).FirstOrDefaultAsync(ct);
        var date = service.StartsUtc is DateTime start
            ? DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(start, HostingService.JordanTime)) : (DateOnly?)null;
        // The host's full fee and Roamly's 20% must be covered.
        return new(conversation, chat.Traveler.AccountId, chat.Traveler.DisplayName, service, date, host?.PartySize,
            host is null ? 1 : (host.FeeMinor * 10 + 7) / 8);
    }

    /// <summary>Sends the offer into the chat, or returns why it cannot be sent.</summary>
    public async Task<string?> SendAsync(Guid supplier, Form form, DateOnly date, short party, long total, int hours, string note,
        string message, CancellationToken ct)
    {
        if (form.FixedDate is DateOnly only) date = only;
        if (form.FixedParty is short group) party = group;
        if (date <= Today) return "Choose a date from tomorrow.";
        if (party < 1 || party > form.Service.Capacity) return "The group is larger than this service takes.";
        if (total < form.LowestMinor || total > 100_000_000) return "The total is lower than the lowest price for this service.";
        if (!await FreeAsync(form.Service.Id, date, party, ct)) return "There are not enough places left for this group.";
        if (await allocations.Calculate(Draft(supplier, form.Traveler, form.Service.Id, date, party, total), ct) is null)
            return "This offer cannot be booked. Check the date, the group and the price.";
        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        await db.ServiceOffers.Where(row => row.ConversationId == form.ConversationId && row.BookingId == null)
            .ExecuteUpdateAsync(set => set.SetProperty(row => row.Withdrawn, true), ct);
        // The message goes first, then the card under it. It also tells the traveler, like any message.
        await ConversationAccess.SendAsync(db, form.ConversationId, supplier, message, ct);
        db.ServiceOffers.Add(new ServiceOffer
        {
            ConversationId = form.ConversationId, ServiceId = form.Service.Id, TravelerId = form.Traveler, PartySize = party,
            ServiceDate = date, TotalMinor = total, Note = note, ExpiresUtc = DateTime.UtcNow.AddHours(hours)
        });
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
        return null;
    }

    /// <summary>Holds the places of an open offer for its traveler. Returns the booking, or null when it can no longer be booked.</summary>
    public async Task<Guid?> ReserveAsync(Guid traveler, Guid offerId, bool requiresPayment, CancellationToken ct)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        var offer = await db.ServiceOffers.SingleOrDefaultAsync(row => row.Id == offerId && row.TravelerId == traveler, ct);
        if (offer is null) return null;
        // The same lock as an ordinary reservation of this service, so two people never take the last places.
        var key = $"roamly-service:{offer.ServiceId}";
        await db.Database.ExecuteSqlInterpolatedAsync($"""
            DECLARE @result int;
            EXEC @result = sp_getapplock @Resource = {key}, @LockMode = 'Exclusive', @LockOwner = 'Transaction', @LockTimeout = 5000;
            IF @result < 0 THROW 51070, 'Reservation is busy.', 1;
            """, ct);
        var now = DateTime.UtcNow;
        if (await db.Bookings.AnyAsync(row => row.BookingId == offer.BookingId && (row.Status == "Confirmed" ||
                (row.Status == "PendingPayment" && row.PaymentExpiresUtc > now)), ct)) return offer.BookingId;
        var service = (await catalog.PublicAsync(ct)).FirstOrDefault(row => row.Id == offer.ServiceId);
        if (service is null || offer.Withdrawn || offer.ExpiresUtc <= now || offer.ServiceDate <= Today ||
            !await FreeAsync(offer.ServiceId, offer.ServiceDate, offer.PartySize, ct)) return null;
        var partner = await db.SupplierServices.Where(row => row.ServiceId == offer.ServiceId).Select(row => row.SupplierId).SingleAsync(ct);
        var booking = Draft(partner, traveler, offer.ServiceId, offer.ServiceDate, offer.PartySize, offer.TotalMinor);
        booking.OfferTitle = service.Title;
        booking.Status = requiresPayment ? "PendingPayment" : "Confirmed";
        booking.PaymentMode = requiresPayment ? "Full" : "None";
        booking.PaymentExpiresUtc = requiresPayment ? BookingSignatures.Deadline(now, offer.ServiceDate) : null;
        booking.ConfirmedUtc = requiresPayment ? null : now;
        booking.TermsSnapshotJson = JsonSerializer.Serialize(new
        {
            Details = $"Private offer: {offer.Note}\n{service.Description}", DetailsArabic = $"عرض خاص: {offer.Note}\n{service.DescriptionArabic ?? service.Description}",
            Date = offer.ServiceDate, Party = offer.PartySize, Total = offer.TotalMinor
        });
        db.Bookings.Add(booking);
        offer.BookingId = booking.BookingId;
        if (requiresPayment)
            BookingSignatures.Notify(db, booking.PartnerId, booking.BookingId, "requested",
                "A booking is waiting for your signature.", $"/agreements/booking/{booking.BookingId}");
        await db.SaveChangesAsync(ct);
        if (requiresPayment && await allocations.Calculate(booking, ct) is null) return null;
        await transaction.CommitAsync(ct);
        return booking.BookingId;
    }

    private static Booking Draft(Guid partner, Guid traveler, Guid service, DateOnly date, short party, long total) => new()
    {
        BookingId = Guid.NewGuid(), PartnerId = partner, TravelerId = traveler, ServiceId = service, ServiceDate = date,
        PartySize = party, GrossMinor = total, CurrencyCode = "JOD", CommissionBasisPoints = 2000
    };

    // A hosted meal is one shared group; any other service counts each day on its own.
    private async Task<bool> FreeAsync(Guid service, DateOnly date, short party, CancellationToken ct)
    {
        if (!(await SeatAvailability.Services(db, [service], null, ct)).TryGetValue(service, out var seats) || seats.Full) return false;
        return seats.Daily ? (await SeatAvailability.TakenByDay(db, service, ct)).GetValueOrDefault(date) + party <= seats.Capacity
            : party <= seats.Left;
    }
}
