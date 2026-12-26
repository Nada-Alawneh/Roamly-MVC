using Roamly.Web.Data;
using Roamly.Web.Data.Entities;
using Roamly.Web.Services.Hosting;

namespace Roamly.Web.Services.Catalog;

public static class AgencyPackageAvailability
{
    public static IQueryable<PartnerProfile> ActiveAgencies(RoamlyDbContext db, DateTime now) =>
        PartnerAccess.Active(db, now).Where(row => row.Account.RoleCode == "Agency");

    /// <summary>A published package whose start day came can no longer be booked, so its office reads "Ended".</summary>
    public static string StatusOf(AgencyPackage package) =>
        package.Status == "Published" && package.StartDate <= DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, HostingService.JordanTime)) ? "Ended" : package.Status;

    /// <summary>Open for booking. Signing and payment come first, so booking closes the day before the start.</summary>
    public static IQueryable<AgencyPackage> Published(RoamlyDbContext db, DateTime now)
    {
        var today = DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(now, HostingService.JordanTime));
        var active = ActiveAgencies(db, now);
        return db.AgencyPackages.Where(row => row.Status == "Published" && row.StartDate > today &&
            row.EndDate != null && row.Capacity != null && active.Any(profile => profile.AccountId == row.AgencyId));
    }
}
