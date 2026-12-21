using Roamly.Web.Data;
using Roamly.Web.Data.Entities;
using Roamly.Web.Services.Hosting;

namespace Roamly.Web.Services.Catalog;

public static class AgencyPackageAvailability
{
    public static IQueryable<PartnerProfile> PaidAgencies(RoamlyDbContext db, DateTime now) =>
        db.PartnerProfiles.Where(row => row.Account.RoleCode == "Agency" && row.ReviewStatus == "Approved" &&
            !row.Account.IsSuspended &&
            db.PlanPurchases.Any(plan => plan.AccountId == row.AccountId && plan.Status == "Paid" && plan.ChargeKind == "Registration" &&
                plan.PlanCodeNavigation.AudienceRole == "Agency") &&
            db.PlanPurchases.Any(plan => plan.AccountId == row.AccountId && plan.Status == "Paid" && plan.ChargeKind == "Subscription" &&
                plan.PlanCodeNavigation.AudienceRole == "Agency" && plan.StartsUtc <= now && plan.EndsUtc > now));

    public static IQueryable<AgencyPackage> Published(RoamlyDbContext db, DateTime now)
    {
        var today = DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(now, HostingService.JordanTime));
        var paid = PaidAgencies(db, now);
        return db.AgencyPackages.Where(row => row.Status == "Published" && row.StartDate >= today &&
            row.EndDate != null && row.Capacity != null && paid.Any(profile => profile.AccountId == row.AgencyId));
    }
}
