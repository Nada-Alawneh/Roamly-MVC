using Microsoft.EntityFrameworkCore;
using Roamly.Web.Data;
using Roamly.Web.Services.Catalog;
using Roamly.Web.Services.Display;
using Roamly.Web.Services.Hosting;

namespace Roamly.Web.Services.Agreements;

public sealed class AgreementTerms(RoamlyDbContext db)
{
    public sealed record Document(string Heading, Guid First, Guid Second, string Terms, string BackLink, bool CanSign = true,
        bool BeforePayment = false, bool SigningClosed = false, bool WithAgency = false, string? TermsArabic = null);
    private static string JordanTime(DateTime utc) =>
        TimeZoneInfo.ConvertTimeFromUtc(utc, HostingService.JordanTime).ToString("yyyy-MM-dd HH:mm");

    private static string ArabicCurrency(string code) => code switch { "JOD" => "د.أ.", "USD" => "دولار أمريكي", _ => code };

    private static string BookingDetails(string snapshot)
    {
        if (BookingContent.Read(snapshot).Details is string details) return details;
        if (PackageChangeService.ReadTerms(snapshot) is { } terms)
            return $"{terms.Start:yyyy-MM-dd} – {terms.End:yyyy-MM-dd}\n{terms.Pickup}\n{(terms.Hotel.Length > 0 ? terms.Hotel + "\n" : "")}{terms.Transport}\n{terms.Itinerary}";
        return "";
    }

    public async Task<Document?> Find(string kind, Guid id, Guid actor, CancellationToken ct)
    {
        switch (kind)
        {
            case "hosting":
                var host = await db.HostingRequests.AsNoTracking().SingleOrDefaultAsync(row => row.Id == id && row.Status == "Accepted" &&
                    (row.HostId == actor || row.SupplierId == actor), ct);
                if (host is null) return null;
                // Added only when the request names a place, so agreements signed before keep their exact words.
                var area = await db.Places.AsNoTracking().Where(place => place.PlaceId == host.PlaceId).Select(place => new { place.EnglishName, place.ArabicName }).SingleOrDefaultAsync(ct);
                return new Document("Hosting agreement", host.SupplierId, host.HostId,
                    $"{host.Dish}\n{(area is null ? "" : $"Where: {area.EnglishName}\n")}{JordanTime(host.StartsUtc)} (Jordan)\nGuests: {host.PartySize}\nHosting fee: {host.FeeMinor / 1000m:F3} {host.CurrencyCode}\n{host.DietaryNotes}\n{host.PrivateMeetingDetails}", $"/hosting/{id}",
                    TermsArabic: $"{Roamly.Web.Services.Hosting.HostDetails.Find(host.Dish)?.Arabic ?? host.Dish}\n{(area is null ? "" : $"المكان: {area.ArabicName}\n")}{JordanTime(host.StartsUtc)} (بتوقيت الأردن)\nعدد الضيوف: {host.PartySize}\nأجر المضيفة: {Price.Amount(host.FeeMinor / 1000m)} {ArabicCurrency(host.CurrencyCode)}\n{host.DietaryNotes}\n{host.PrivateMeetingDetails}");
            case "activity":
                var activity = await db.CoordinationRequests.AsNoTracking().SingleOrDefaultAsync(row => row.RequestId == id &&
                    row.Status == "Confirmed" && (row.SupplierId == actor || row.AgencyId == actor), ct);
                if (activity is null) return null;
                return new Document("Activity agreement", activity.AgencyId, activity.SupplierId,
                    $"{activity.Activity}\n{activity.ActivityLocalTime:yyyy-MM-dd HH:mm} (Jordan)\n{(activity.PerPerson ? "Guests, up to" : "Guests")}: {activity.GroupSize}\n{(activity.PerPerson ? "Price for each traveler" : "Group total")}: {activity.QuotedMinor / 1000m:F3} {activity.CurrencyCode}\n{activity.RequestDetails}", $"/agency/activity/{id}",
                    TermsArabic: $"{activity.Activity}\n{activity.ActivityLocalTime:yyyy-MM-dd HH:mm} (بتوقيت الأردن)\n{(activity.PerPerson ? "أكبر عدد ضيوف" : "عدد الضيوف")}: {activity.GroupSize}\n{(activity.PerPerson ? "السعر لكل مسافر" : "إجمالي المجموعة")}: {Price.Amount((activity.QuotedMinor ?? 0) / 1000m)} {ArabicCurrency(activity.CurrencyCode)}\n{activity.RequestDetails}");
            case "booking":
                var booking = await db.Bookings.AsNoTracking().Include(row => row.CurrencyCodeNavigation)
                    .SingleOrDefaultAsync(row => row.BookingId == id && (row.Status == "Confirmed" || (row.Status == "Cancelled" && row.ConfirmedUtc != null) ||
                            (row.PaymentMode != "None" && row.Status == "PendingPayment")) &&
                        (row.TravelerId == actor || row.PartnerId == actor), ct);
                if (booking is null) return null;
                var whole = booking.GrossMinor / (decimal)Math.Pow(10, booking.CurrencyCodeNavigation.MinorUnitDigits);
                var beforePayment = BookingSignatures.IsOpen(booking, DateTime.UtcNow);
                // Signing closes with the payment. Only a booking made without payment is signed after it is confirmed.
                var canSign = beforePayment || (booking.Status == "Confirmed" && !BookingSignatures.Required(booking));
                var snapshot = BookingContent.Read(booking.TermsSnapshotJson);
                var agreedDate = snapshot.Date ?? booking.ServiceDate;
                var title = (await BookingContent.ArabicTitlesAsync(db, [id], ct)).GetValueOrDefault(id, booking.OfferTitle);
                return new Document("Booking agreement", booking.TravelerId, booking.PartnerId,
                    $"{booking.OfferTitle}\n{agreedDate:yyyy-MM-dd}\nGuests: {booking.PartySize}\nBooking total: {whole} {booking.CurrencyCode}\n{BookingDetails(booking.TermsSnapshotJson)}",
                    booking.TravelerId == actor ? $"/jordan/my-trips#booking-{id}" : BookingSignatures.PartnerPage(booking) + $"#booking-{id}",
                    canSign, beforePayment, !canSign, booking.ServiceId == null,
                    $"{title}\n{agreedDate:yyyy-MM-dd}\nعدد المسافرين: {booking.PartySize}\nإجمالي الحجز: {whole} {ArabicCurrency(booking.CurrencyCode)}\n{snapshot.DetailsArabic ?? BookingDetails(booking.TermsSnapshotJson)}");
            default:
                return null;
        }
    }
}
