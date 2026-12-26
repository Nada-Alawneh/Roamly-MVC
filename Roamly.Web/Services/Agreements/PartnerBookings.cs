using Microsoft.EntityFrameworkCore;
using Roamly.Web.Data;

namespace Roamly.Web.Services.Agreements;

/// <summary>The bookings a supplier or a travel agency works on: open requests first, then the confirmed ones.</summary>
public static class PartnerBookings
{
    public sealed record Row(Guid Id, string Title, string Traveler, DateOnly Date, short PartySize, string Status, string PaymentMode, bool PartnerSigned, bool TravelerSigned,
        long GrossMinor, string Currency, byte Digits, bool Package, string? Photo)
    {
        public DateOnly LastDay { get; init; }
    }

    public static async Task<List<Row>> ListAsync(RoamlyDbContext db, Guid partner, CancellationToken ct)
    {
        var now = DateTime.UtcNow;
        var bookings = db.Bookings.AsNoTracking().Where(row => row.PartnerId == partner &&
                (row.ConfirmedUtc != null || (row.Status == "PendingPayment" && row.PaymentMode != "None" && row.PaymentExpiresUtc > now)));
        var lastDays = await BookingDesk.LastDays(bookings, ct);
        return (await bookings.OrderByDescending(row => row.Status == "PendingPayment").ThenByDescending(row => row.ServiceDate)
            .Select(row => new Row(row.BookingId, row.OfferTitle, row.Traveler.DisplayName, row.ServiceDate, row.PartySize, row.Status, row.PaymentMode,
                db.AgreementSignatures.Any(signature => signature.AgreementKind == "booking" && signature.AgreementId == row.BookingId && signature.SignerId == partner),
                db.AgreementSignatures.Any(signature => signature.AgreementKind == "booking" && signature.AgreementId == row.BookingId && signature.SignerId == row.TravelerId),
                row.GrossMinor, row.CurrencyCode, row.CurrencyCodeNavigation.MinorUnitDigits, row.ServiceId == null,
                db.OfferMedia.Where(media => media.MediaKind == "Image" && ((row.ServiceId != null && media.ServiceId == row.ServiceId) || (row.PackageId != null && media.PackageId == row.PackageId)))
                    .OrderBy(media => media.SortOrder).Select(media => media.StorageKey).FirstOrDefault()))
            .ToListAsync(ct)).Select(row => row with { LastDay = lastDays[row.Id] }).ToList();
    }
}
