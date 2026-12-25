using Microsoft.EntityFrameworkCore;
using Roamly.Web.Data;
using Roamly.Web.Data.Entities;
using Roamly.Web.Services.Hosting;

namespace Roamly.Web.Services.Payments;

public sealed class BookingAllocationService(RoamlyDbContext db)
{
    public sealed record Allocation(Guid AccountId, long Amount, string Key);
    public sealed record Quote(long Commission, IReadOnlyList<Allocation> Allocations);

    public async Task<Quote?> Calculate(Booking booking, CancellationToken ct)
    {
        var commission = booking.CommissionMinor ?? 0;
        var partnerRemaining = booking.GrossMinor - commission;
        List<Allocation> entries = [];

        async Task<long?> CoverHost(Guid serviceId, Guid supplierId, DateOnly date, short guests, long supplierAmount)
        {
            var requests = await db.HostingRequests.AsNoTracking()
                .Where(row => row.ServiceId == serviceId && row.SupplierId == supplierId && row.Status == "Accepted")
                .ToListAsync(ct);
            if (requests.Count == 0) return supplierAmount;
            if (requests.Count != 1) return null;
            var agreement = requests[0];
            var hostingDate = DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(agreement.StartsUtc, HostingService.JordanTime));
            if (hostingDate != date || agreement.PartySize != guests || agreement.CurrencyCode != booking.CurrencyCode ||
                agreement.FeeMinor > supplierAmount) return null;
            var key = $"host:{agreement.Id:N}";
            if (entries.Any(row => row.Key == key) || await db.BookingPayouts.AnyAsync(row => row.TransferKey == key &&
                    row.BookingId != booking.BookingId, ct)) return null;
            if (agreement.FeeMinor > 0) entries.Add(new(agreement.HostId, agreement.FeeMinor, key));
            return supplierAmount - agreement.FeeMinor;
        }

        if (booking.ServiceId is Guid serviceId)
        {
            var remainder = await CoverHost(serviceId, booking.PartnerId, booking.ServiceDate, booking.PartySize, partnerRemaining);
            if (remainder is null) return null;
            partnerRemaining = remainder.Value;
        }
        else if (booking.PackageId is Guid packageId)
        {
            var activities = await db.CoordinationRequests.AsNoTracking()
                .Where(row => row.PackageId == packageId && row.Status == "Confirmed").OrderBy(row => row.RequestId).ToListAsync(ct);
            var packageStart = await db.AgencyPackages.Where(row => row.PackageId == packageId).Select(row => row.StartDate).SingleAsync(ct);
            if (activities.Count > 0 && (packageStart != booking.ServiceDate ||
                (booking.CustomOfferId != null && PackageChangeEnd(booking) != await db.AgencyPackages
                    .Where(row => row.PackageId == packageId).Select(row => row.EndDate).SingleAsync(ct))))
                return null;

            foreach (var activity in activities)
            {
                if (activity.CurrencyCode != booking.CurrencyCode || activity.QuotedMinor is not long quoted ||
                    (activity.PerPerson ? booking.PartySize > activity.GroupSize : activity.GroupSize != booking.PartySize)) return null;
                var fee = activity.PerPerson ? quoted * booking.PartySize : quoted;
                if (fee > partnerRemaining) return null;
                // A price for each traveler is paid again with every booking; a group price is paid once.
                var key = activity.PerPerson ? $"activity:{activity.RequestId:N}:{booking.BookingId:N}" : $"activity:{activity.RequestId:N}";
                if (await db.BookingPayouts.AnyAsync(row => row.TransferKey == key && row.BookingId != booking.BookingId, ct))
                    return null;
                var supplierRemaining = !activity.PerPerson && activity.ServiceId is Guid activityService
                    ? await CoverHost(activityService, activity.SupplierId, DateOnly.FromDateTime(activity.ActivityLocalTime), activity.GroupSize, fee)
                    : fee;
                if (supplierRemaining is null) return null;
                if (supplierRemaining > 0) entries.Add(new(activity.SupplierId, supplierRemaining.Value, key));
                partnerRemaining -= fee;
            }
        }

        if (partnerRemaining > 0) entries.Add(new(booking.PartnerId, partnerRemaining, $"partner:{booking.BookingId:N}"));
        if (entries.Sum(row => row.Amount) + commission != booking.GrossMinor) return null;
        return new Quote(commission, entries);
    }

    private static DateOnly? PackageChangeEnd(Booking booking) =>
        Roamly.Web.Services.Catalog.PackageChangeService.ReadTerms(booking.TermsSnapshotJson)?.End;
}
