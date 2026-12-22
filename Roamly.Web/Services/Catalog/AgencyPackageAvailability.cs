using Roamly.Web.Data;
using Roamly.Web.Data.Entities;
using Roamly.Web.Services.Hosting;

namespace Roamly.Web.Services.Catalog;

public static class AgencyPackageAvailability
{
    public static IQueryable<PartnerProfile> ActiveAgencies(RoamlyDbContext db, DateTime now) =>
        PartnerAccess.Active(db, now).Where(row => row.Account.RoleCode == "Agency");

    public static IQueryable<AgencyPackage> Published(RoamlyDbContext db, DateTime now)
    {
        var today = DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(now, HostingService.JordanTime));
        var active = ActiveAgencies(db, now);
        return db.AgencyPackages.Where(row => row.Status == "Published" && row.StartDate >= today &&
            row.EndDate != null && row.Capacity != null && active.Any(profile => profile.AccountId == row.AgencyId));
    }
}
