using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Roamly.Web.Data;
using Roamly.Web.Services.Hosting;

namespace Roamly.Web.Services.Agreements;

public sealed class AgreementTerms(RoamlyDbContext db)
{
    public sealed record Document(string Heading, Guid First, Guid Second, string Terms, string BackLink, bool CanSign = true,
        bool BeforePayment = false, bool PaymentRequiredForService = false);
    private static string JordanTime(DateTime utc) =>
        TimeZoneInfo.ConvertTimeFromUtc(utc, HostingService.JordanTime).ToString("yyyy-MM-dd HH:mm");

    private static string BookingDetails(string snapshot)
    {
        using var json = JsonDocument.Parse(snapshot);
        var root = json.RootElement;
        if (root.ValueKind != JsonValueKind.Object) return "";
        if (root.TryGetProperty("Details", out var details) || root.TryGetProperty("details", out details))
            return details.ValueKind == JsonValueKind.String ? details.GetString() ?? "" : "";
        if (Roamly.Web.Services.Catalog.PackageChangeService.ReadTerms(snapshot) is { } terms)
            return $"{terms.Start:yyyy-MM-dd} – {terms.End:yyyy-MM-dd}\n{terms.Pickup}\n{terms.Hotel}\n{terms.Transport}\n{terms.Itinerary}";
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
                return new Document("Hosting agreement", host.SupplierId, host.HostId,
                    $"{host.Dish}\n{JordanTime(host.StartsUtc)} (Jordan)\nGuests: {host.PartySize}\nHosting fee: {host.FeeMinor / 1000m:F3} {host.CurrencyCode}\n{host.DietaryNotes}\n{host.PrivateMeetingDetails}", $"/hosting/{id}");
            case "activity":
                var activity = await db.CoordinationRequests.AsNoTracking().SingleOrDefaultAsync(row => row.RequestId == id &&
                    row.Status == "Confirmed" && (row.SupplierId == actor || row.AgencyId == actor), ct);
                if (activity is null) return null;
                return new Document("Activity agreement", activity.AgencyId, activity.SupplierId,
                    $"{activity.Activity}\n{activity.ActivityLocalTime:yyyy-MM-dd HH:mm} (Jordan)\nGuests: {activity.GroupSize}\nGroup total: {activity.QuotedMinor / 1000m:F3} {activity.CurrencyCode}\n{activity.RequestDetails}", $"/agencyDashboard/package-studio/activity/{id}");
            case "booking":
                var booking = await db.Bookings.AsNoTracking().Include(row => row.CurrencyCodeNavigation)
                    .SingleOrDefaultAsync(row => row.BookingId == id && (row.Status == "Confirmed" || (row.Status == "Cancelled" && row.ConfirmedUtc != null) ||
                            (row.ServiceId != null && row.PaymentMode != "None" && row.Status == "PendingPayment")) &&
                        (row.TravelerId == actor || row.PartnerId == actor), ct);
                if (booking is null) return null;
                var whole = booking.GrossMinor / (decimal)Math.Pow(10, booking.CurrencyCodeNavigation.MinorUnitDigits);
                var beforePayment = ServiceBookingSignatures.IsOpen(booking, DateTime.UtcNow);
                var serviceAgreement = ServiceBookingSignatures.Required(booking);
                return new Document("Booking agreement", booking.TravelerId, booking.PartnerId,
                    $"{booking.OfferTitle}\n{booking.ServiceDate:yyyy-MM-dd}\nGuests: {booking.PartySize}\nBooking total: {whole} {booking.CurrencyCode}\n{BookingDetails(booking.TermsSnapshotJson)}",
                    serviceAgreement ? (booking.TravelerId == actor ? $"/jordan/my-trips#booking-{id}" : "/supplierDashboard/catalog#supplier-bookings-title") : $"/booking-alternatives/{id}",
                    beforePayment || (!serviceAgreement && booking.Status == "Confirmed"), beforePayment, serviceAgreement);
            case "offer":
                var item = await db.CustomPackageOffers.AsNoTracking().Where(row => row.CustomOfferId == id && row.Status == "Accepted")
                    .Join(db.AgencyPackages, offer => offer.PackageId, package => package.PackageId, (offer, package) => new { offer, package.AgencyId, package.Title })
                    .SingleOrDefaultAsync(row => row.offer.TravelerId == actor || row.AgencyId == actor, ct);
                if (item is null) return null;
                return new Document("Private offer agreement", item.offer.TravelerId, item.AgencyId,
                    $"{item.Title}\nGuests: {item.offer.PartySize}\nGroup total: {item.offer.TotalMinor / 1000m:F3} {item.offer.CurrencyCode}\n{BookingDetails(item.offer.ProposedTermsJson)}", $"/package-changes/{item.offer.ConversationId}");
            case "replacement":
                var revision = await db.BookingRevisions.AsNoTracking().Where(row => row.Id == id && row.Status == "Accepted")
                    .Join(db.Bookings, row => row.BookingId, booking => booking.BookingId, (row, booking) => new { row, booking })
                    .SingleOrDefaultAsync(pair => pair.booking.TravelerId == actor || pair.booking.PartnerId == actor, ct);
                if (revision is null) return null;
                var terms = Roamly.Web.Controllers.BookingAlternativesController.Read(revision.row.TermsJson);
                return terms is null ? null : new Document("Replacement agreement", revision.booking.TravelerId, revision.booking.PartnerId,
                    $"{revision.booking.OfferTitle}\n{terms.After}\n{revision.row.Reason}", $"/booking-alternatives/{revision.booking.BookingId}");
            case "application":
                var application = await db.AccountReviews.AsNoTracking().SingleOrDefaultAsync(row => row.Id == id && row.Status == "Approved" &&
                    row.ReviewerId != null && (row.AccountId == actor || row.ReviewerId == actor), ct);
                if (application?.ReviewerId is not Guid reviewer) return null;
                return new Document("Application approval acknowledgment", application.AccountId, reviewer,
                    $"Approved on {application.DecidedUtc:yyyy-MM-dd}\n{application.ApplicationDetails}", "/billing");
            default:
                return null;
        }
    }
}
