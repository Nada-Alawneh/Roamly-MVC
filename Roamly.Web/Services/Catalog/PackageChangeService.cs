using System.Data;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Roamly.Web.Data;
using Roamly.Web.Data.Entities;
using Roamly.Web.Services.Agreements;
using Roamly.Web.Services.Hosting;

namespace Roamly.Web.Services.Catalog;

public sealed class PackageChangeService(RoamlyDbContext db, Roamly.Web.Services.Payments.BookingAllocationService allocations)
{
    public sealed record Terms(DateOnly Start, DateOnly End, string Pickup, string Hotel, string Transport, string Itinerary);
    public sealed record OfferCard(Guid Id, short PartySize, string Origin, long TotalMinor, string Currency,
        byte Digits, string Status, DateTime? ExpiresUtc, Terms? Terms, Guid? BookingId, DateTime CreatedUtc);

    /// <summary>What a private offer may change. Dates and prices that suppliers signed for stay as they are.</summary>
    public sealed record Limits(bool DatesFixed, short FewestGuests, int MostGuests, long GroupMinor, long TravelerMinor, Terms? Start)
    {
        /// <summary>The suppliers and Roamly's 20% are covered by this total.</summary>
        public long LowestMinor(int guests) => ((GroupMinor + TravelerMinor * guests) * 10 + 7) / 8;
    }

    /// <summary>The limits, with the published package written out so the agency edits only what changes.</summary>
    public async Task<Limits?> LimitsAsync(Guid packageId, CancellationToken ct, bool arabic = false)
    {
        var package = await db.AgencyPackages.AsNoTracking().Where(row => row.PackageId == packageId && row.Capacity != null)
            .Select(row => new { row.Capacity, row.StartDate, row.EndDate, MeetingPoint = arabic ? row.PickupArabic ?? row.MeetingPoint : row.MeetingPoint, row.Transport }).SingleOrDefaultAsync(ct);
        if (package is null) return null;
        var days = await db.PackageDays.AsNoTracking().Where(row => row.PackageId == packageId).OrderBy(row => row.DayNumber)
            .Select(row => new { row.DayNumber, Title = arabic ? row.TitleArabic ?? row.Title : row.Title, Details = arabic ? row.DetailsArabic ?? row.Details : row.Details,
                TransportDetails = arabic ? row.TransportArabic ?? row.TransportDetails : row.TransportDetails, row.HotelName }).ToListAsync(ct);
        var activities = await db.CoordinationRequests.AsNoTracking().Where(row => row.PackageId == packageId && row.Status == "Confirmed")
            .Select(row => new { row.PerPerson, row.GroupSize, Minor = row.QuotedMinor ?? 0 }).ToListAsync(ct);
        var held = await SeatAvailability.Held(db, DateTime.UtcNow).Where(row => row.PackageId == packageId).SumAsync(row => (int)row.PartySize, ct);
        var group = activities.Where(row => !row.PerPerson).ToList();
        var most = activities.Select(row => (int)row.GroupSize).Append(package.Capacity!.Value - held).Min();
        static string Join(IEnumerable<string?> parts, string between) => string.Join(between, parts.Where(part => !string.IsNullOrWhiteSpace(part)).Select(part => part!.Trim()).Distinct());
        return new(activities.Count > 0, group.Count > 0 ? group.Max(row => row.GroupSize) : (short)1, most,
            group.Sum(row => row.Minor), activities.Where(row => row.PerPerson).Sum(row => row.Minor),
            package is { StartDate: DateOnly start, EndDate: DateOnly end }
                ? new(start, end, package.MeetingPoint ?? "", Join(days.Select(row => row.HotelName), ", "),
                    Join(days.Any(row => !string.IsNullOrWhiteSpace(row.TransportDetails)) ? days.Select(row => row.TransportDetails) : [package.Transport], ", "),
                    Join(days.Select(row => $"{row.DayNumber}. {row.Title}: {row.Details}"), "\n"))
                : null);
    }

    public IQueryable<Conversation> Threads(Guid accountId, bool isAgency) =>
        db.Conversations.Where(thread => thread.ConversationKind == "PackageInquiry" && thread.Package != null &&
            thread.ConversationParticipants.Any(row => row.AccountId == accountId) &&
            (isAgency ? thread.Package.AgencyId == accountId : thread.Package.AgencyId != accountId));

    public async Task<Guid?> StartAsync(Guid packageId, Guid travelerId, string message, CancellationToken ct)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        var package = await AgencyPackageAvailability.Published(db, DateTime.UtcNow).AsNoTracking()
            .SingleOrDefaultAsync(row => row.PackageId == packageId, ct);
        if (package is null) return null;

        var id = await Threads(travelerId, false).Where(thread => thread.PackageId == packageId)
            .OrderBy(thread => thread.StartedUtc).Select(thread => (Guid?)thread.ConversationId).FirstOrDefaultAsync(ct);
        if (id is null)
        {
            var conversation = new Conversation
            {
                ConversationId = Guid.NewGuid(), ConversationKind = "PackageInquiry", PackageId = packageId,
                ConversationParticipants = [new() { AccountId = travelerId }, new() { AccountId = package.AgencyId }]
            };
            db.Conversations.Add(conversation);
            id = conversation.ConversationId;
            await db.SaveChangesAsync(ct);
        }
        await Roamly.Web.Services.Hosting.ConversationAccess.SendAsync(db, id.Value, travelerId, message, ct);
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
        return id;
    }

    public async Task<List<OfferCard>> OffersAsync(Guid threadId, CancellationToken ct)
    {
        var now = DateTime.UtcNow;
        var rows = await db.CustomPackageOffers.AsNoTracking().Where(row => row.ConversationId == threadId)
            .OrderByDescending(row => row.CreatedUtc).Select(row => new
            {
                row.CustomOfferId, row.PartySize, row.Origin, row.TotalMinor, row.CurrencyCode, row.CurrencyCodeNavigation.MinorUnitDigits,
                row.Status, row.ExpiresUtc, row.ProposedTermsJson, row.CreatedUtc,
                BookingId = row.Bookings.Where(booking => booking.Status == "Confirmed" ||
                    (booking.Status == "PendingPayment" && booking.PaymentExpiresUtc > now))
                    .OrderByDescending(booking => booking.CreatedUtc).Select(booking => (Guid?)booking.BookingId).FirstOrDefault()
            }).ToListAsync(ct);
        return rows.Select(row => new OfferCard(row.CustomOfferId, row.PartySize, row.Origin, row.TotalMinor, row.CurrencyCode,
            row.MinorUnitDigits, row.BookingId is null && row.ExpiresUtc <= now && (row.Status is "Offered" or "Accepted") ? "Expired" : row.Status,
            row.ExpiresUtc, ReadTerms(row.ProposedTermsJson), row.BookingId, row.CreatedUtc)).ToList();
    }

    public async Task<bool> ProposeAsync(Guid agencyId, Guid threadId, short partySize, string origin, long minor,
        int validityHours, Terms terms, CancellationToken ct)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        var now = DateTime.UtcNow;
        var context = await Threads(agencyId, true).Where(thread => thread.ConversationId == threadId)
            .Select(thread => new { PackageId = thread.PackageId!.Value, thread.Package!.Capacity, thread.Package.Audience,
                TravelerId = thread.ConversationParticipants.Where(row => row.Account.RoleCode == "Traveler" && !row.Account.IsSuspended)
                    .Select(row => (Guid?)row.AccountId).SingleOrDefault() }).SingleOrDefaultAsync(ct);
        if (context?.TravelerId is not Guid travelerId || context.Capacity is not short capacity || partySize > capacity ||
            (context.Audience != "Both" && context.Audience != origin) ||
            !await AgencyPackageAvailability.Published(db, now).AnyAsync(row => row.PackageId == context.PackageId, ct) ||
            await PartnerSignatures.Missing(db, "package", context.PackageId, ct) ||
            !await MatchesConfirmedActivities(context.PackageId, partySize, terms, ct) ||
            await db.CoordinationRequests.Where(row => row.PackageId == context.PackageId && row.Status == "Confirmed")
                .SumAsync(row => (row.QuotedMinor ?? 0) * (row.PerPerson ? partySize : 1), ct) > minor * 8 / 10 ||
            // An offer nobody can book is never sent: the package must still have the seats.
            await SeatAvailability.Held(db, now).Where(row => row.PackageId == context.PackageId).SumAsync(row => (int)row.PartySize, ct) + partySize > capacity)
            return false;

        var current = db.CustomPackageOffers.Where(row => row.ConversationId == threadId);
        if (await current.AnyAsync(row => row.Status == "Accepted" &&
                (row.ExpiresUtc > now || row.Bookings.Any(booking => booking.Status == "Confirmed" ||
                    (booking.Status == "PendingPayment" && booking.PaymentExpiresUtc > now))), ct))
            return false;

        await current.Where(row => row.Status == "Offered")
            .ExecuteUpdateAsync(set => set.SetProperty(row => row.Status, "Withdrawn"), ct);
        db.CustomPackageOffers.Add(new CustomPackageOffer
        {
            ConversationId = threadId, PackageId = context.PackageId, TravelerId = travelerId, PartySize = partySize, Origin = origin,
            CurrencyCode = "JOD", TotalMinor = minor, ProposedTermsJson = JsonSerializer.Serialize(terms, JsonSerializerOptions.Web),
            Status = "Offered", ExpiresUtc = now.AddHours(validityHours)
        });
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
        return true;
    }

    public async Task<bool> AcceptAsync(Guid travelerId, Guid threadId, Guid offerId, CancellationToken ct)
    {
        var now = DateTime.UtcNow;
        var published = AgencyPackageAvailability.Published(db, now);
        return await db.CustomPackageOffers.Where(offer => offer.CustomOfferId == offerId &&
                offer.ConversationId == threadId && offer.TravelerId == travelerId && offer.Status == "Offered" &&
                offer.ExpiresUtc > now && published.Any(package => package.PackageId == offer.PackageId))
            .ExecuteUpdateAsync(set => set.SetProperty(offer => offer.Status, "Accepted"), ct) == 1;
    }

    public async Task<Guid?> BookAsync(Guid travelerId, Guid threadId, Guid offerId, bool requiresPayment, CancellationToken ct)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        // Serialize reservations against the same package inventory.
        var packageId = await db.CustomPackageOffers.Where(row => row.CustomOfferId == offerId &&
            row.ConversationId == threadId && row.TravelerId == travelerId).Select(row => (Guid?)row.PackageId).SingleOrDefaultAsync(ct);
        if (packageId is null) return null;
        var key = $"roamly-package:{packageId}";
        await db.Database.ExecuteSqlInterpolatedAsync($"""
            DECLARE @result int;
            EXEC @result = sp_getapplock @Resource = {key}, @LockMode = 'Exclusive', @LockOwner = 'Transaction', @LockTimeout = 5000;
            IF @result < 0 THROW 51070, 'Package reservation is busy.', 1;
            """, ct);
        var now = DateTime.UtcNow;
        var current = db.Bookings.Where(row => row.PackageId == packageId && (row.Status == "Confirmed" ||
            (row.Status == "PendingPayment" && row.PaymentExpiresUtc > now)));
        var existing = await current.Where(row => row.CustomOfferId == offerId && row.TravelerId == travelerId)
            .Select(row => (Guid?)row.BookingId).FirstOrDefaultAsync(ct);
        if (existing is not null) return existing;
        var offer = await db.CustomPackageOffers.AsNoTracking().SingleOrDefaultAsync(row => row.CustomOfferId == offerId &&
            row.TravelerId == travelerId && row.ConversationId == threadId && row.Status == "Accepted" && row.ExpiresUtc > now, ct);
        var package = await AgencyPackageAvailability.Published(db, now).AsNoTracking().SingleOrDefaultAsync(row => row.PackageId == packageId, ct);
        if (offer is null || package?.Capacity is not short capacity || ReadTerms(offer.ProposedTermsJson) is not Terms terms ||
            terms.Start <= DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(now, HostingService.JordanTime)) ||
            await PartnerSignatures.Missing(db, "package", offer.PackageId, ct) ||
            !await MatchesConfirmedActivities(offer.PackageId, offer.PartySize, terms, ct) ||
            await current.SumAsync(row => (int)row.PartySize, ct) + offer.PartySize > capacity)
            return null;

        var booking = new Booking
        {
            BookingId = Guid.NewGuid(), PackageId = offer.PackageId, PartnerId = package.AgencyId, TravelerId = travelerId,
            CustomOfferId = offerId, ServiceDate = terms.Start, PartySize = offer.PartySize, OfferTitle = package.Title,
            CurrencyCode = offer.CurrencyCode, GrossMinor = offer.TotalMinor, TermsSnapshotJson = offer.ProposedTermsJson,
            Status = requiresPayment ? "PendingPayment" : "Confirmed", PaymentMode = requiresPayment ? "Full" : "None",
            PaymentExpiresUtc = requiresPayment ? BookingSignatures.Deadline(now, terms.Start) : null, ConfirmedUtc = requiresPayment ? null : now
        };
        db.Bookings.Add(booking);
        if (requiresPayment)
            BookingSignatures.Notify(db, booking.PartnerId, booking.BookingId, "requested",
                "A booking is waiting for your signature.", $"/agreements/booking/{booking.BookingId}");
        await db.SaveChangesAsync(ct);
        // Same rule as a normal reservation: no signatures on a booking that checkout would refuse.
        if (requiresPayment && await allocations.Calculate(booking, ct) is null) return null;
        await transaction.CommitAsync(ct);
        return booking.BookingId;
    }

    private async Task<bool> MatchesConfirmedActivities(Guid packageId, short partySize, Terms terms, CancellationToken ct) =>
        !await db.CoordinationRequests.AnyAsync(row => row.PackageId == packageId && row.Status == "Confirmed" &&
            ((row.PerPerson ? row.GroupSize < partySize : row.GroupSize != partySize) || row.AgencyPackage.StartDate != terms.Start ||
                row.AgencyPackage.EndDate != terms.End), ct);

    public static Terms? ReadTerms(string json)
    {
        try
        {
            var terms = JsonSerializer.Deserialize<Terms>(json, JsonSerializerOptions.Web);
            return terms is not null && terms.Start != default && terms.End >= terms.Start &&
                !string.IsNullOrWhiteSpace(terms.Itinerary) ? terms : null;
        }
        catch (JsonException) { return null; }
    }
}
