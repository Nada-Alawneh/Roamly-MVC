using Microsoft.EntityFrameworkCore;
using Roamly.Web.Data;
using Roamly.Web.Data.Entities;

namespace Roamly.Web.Services.Agreements;

/// <summary>What a booking needs next, in the same words for its row, its page and the notice about it.</summary>
public static class BookingDesk
{
    public static readonly string[] Steps = ["Reservation", "Both signatures", "Payment with JoPACC", "Confirmation"];

    /// <summary>The first group always holds what the reader can do now.</summary>
    public const string Groups = "Needs you|Waiting|Confirmed|Ended";

    public sealed record Facts(string Title, string? Photo, DateOnly Date, short People, string Total, string Other, bool Package, string Status, string Group, int Step,
        string? Invoice, string? Refund, bool CanRefund, DateTime? Deadline);

    public static (string Status, string Group, int Step) Read(bool open, string saved, bool traveler, bool travelerSigned, bool partnerSigned, bool package, DateOnly lastDay)
    {
        if (!open)
            return saved == "PendingPayment" ? ("Reservation expired", "Ended", 0)
                : saved == "Confirmed" && lastDay < Today ? ("Completed", "Ended", 4)
                : (saved, saved == "Confirmed" ? "Confirmed" : "Ended", saved == "Confirmed" ? 4 : 0);
        if (travelerSigned && partnerSigned) return traveler ? ("Ready for payment", "Needs you", 2) : ("Waiting for traveler payment", "Waiting", 2);
        if (!(traveler ? travelerSigned : partnerSigned)) return ("Your signature is needed", "Needs you", 1);
        return (traveler ? package ? "Waiting for travel agency signature" : "Waiting for supplier signature" : "Waiting for traveler signature", "Waiting", 1);
    }

    /// <summary>A refund is for a trip that cannot go ahead or did not go as agreed, so it closes one week after the last day.</summary>
    public const int RefundDays = 7;

    public static bool RefundOpen(DateOnly lastDay) => lastDay.AddDays(RefundDays) >= Today;

    /// <summary>The choices of the date filter in lists, soonest first.</summary>
    public const string DateGroups = "Within 7 days|Within 30 days|Later|Past";
    public static string DateGroup(DateOnly date) => date < Today ? "Past" : date < Today.AddDays(7) ? "Within 7 days"
        : date < Today.AddDays(30) ? "Within 30 days" : "Later";

    public static DateOnly Today => DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, Roamly.Web.Services.Hosting.HostingService.JordanTime));

    /// <summary>The day each trip ends: a private offer keeps its own dates, a package ends on its last day, a service on its visit day.</summary>
    public static async Task<Dictionary<Guid, DateOnly>> LastDays(IQueryable<Booking> bookings, CancellationToken ct) =>
        (await bookings.Select(row => new { row.BookingId, row.ServiceDate, row.CustomOfferId, row.TermsSnapshotJson,
                End = row.AgencyPackage != null ? row.AgencyPackage.EndDate : null }).ToListAsync(ct))
            .ToDictionary(row => row.BookingId, row => (row.CustomOfferId != null ? Roamly.Web.Services.Catalog.PackageChangeService.ReadTerms(row.TermsSnapshotJson)?.End : row.End) ?? row.ServiceDate);

    public static async Task<IReadOnlyDictionary<Guid, string>> Photos(RoamlyDbContext db, IQueryable<Booking> bookings, CancellationToken ct) =>
        (await bookings.Select(row => new { row.BookingId, Photo = db.OfferMedia.Where(media => media.MediaKind == "Image" &&
                ((row.ServiceId != null && media.ServiceId == row.ServiceId) || (row.PackageId != null && media.PackageId == row.PackageId)))
                .OrderBy(media => media.SortOrder).Select(media => media.StorageKey).FirstOrDefault() }).ToListAsync(ct))
            .Where(row => row.Photo != null).ToDictionary(row => row.BookingId, row => row.Photo!);

    public static async Task<Facts?> Find(RoamlyDbContext db, Guid id, Guid actor, bool refunds, CancellationToken ct)
    {
        var booking = await db.Bookings.AsNoTracking().Include(row => row.CurrencyCodeNavigation)
            .SingleOrDefaultAsync(row => row.BookingId == id && (row.TravelerId == actor || row.PartnerId == actor), ct);
        if (booking is null) return null;
        var traveler = booking.TravelerId == actor;
        var signers = await db.AgreementSignatures.Where(row => row.AgreementKind == "booking" && row.AgreementId == id).Select(row => row.SignerId).ToListAsync(ct);
        var package = booking.ServiceId == null;
        var lastDay = (await LastDays(db.Bookings.Where(row => row.BookingId == id), ct))[id];
        var open = BookingSignatures.IsOpen(booking, DateTime.UtcNow);
        var (status, group, step) = Read(open, booking.Status, traveler,
            signers.Contains(booking.TravelerId), signers.Contains(booking.PartnerId), package, lastDay);
        var other = traveler
            ? await db.PartnerProfiles.Where(row => row.AccountId == booking.PartnerId).Select(row => row.BusinessName).FirstOrDefaultAsync(ct)
            : await db.Accounts.Where(row => row.AccountId == booking.TravelerId).Select(row => row.DisplayName).FirstOrDefaultAsync(ct);
        Guid? receipt = traveler
            ? await db.PaymentShares.Where(row => row.BookingId == id && row.PayerId == actor && row.PaidUtc != null).Select(row => (Guid?)row.ShareId).FirstOrDefaultAsync(ct)
            : await db.BookingPayouts.Where(row => row.BookingId == id && row.BeneficiaryId == actor).Select(row => (Guid?)row.Id).FirstOrDefaultAsync(ct);
        var digits = booking.CurrencyCodeNavigation.MinorUnitDigits;
        return new(booking.OfferTitle, (await Photos(db, db.Bookings.Where(row => row.BookingId == id), ct)).GetValueOrDefault(id), booking.ServiceDate, booking.PartySize,
            Money(booking.GrossMinor, digits, booking.CurrencyCode), other ?? "Roamly", package, status, group, step,
            receipt is null ? null : $"/billing/{(traveler ? "payment" : "transfer")}/{receipt}",
            await db.BookingRefunds.Where(row => row.BookingId == id).Select(row => row.Status).FirstOrDefaultAsync(ct),
            refunds && booking.Status == "Confirmed" && booking.PaymentMode != "None" && RefundOpen(lastDay), open ? booking.PaymentExpiresUtc : null);
    }

    public static string Money(long minor, byte digits, string currency) => Roamly.Web.Services.Display.Price.Text(minor, digits, currency);
}
