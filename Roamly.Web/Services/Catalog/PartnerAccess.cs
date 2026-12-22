using Roamly.Web.Data;
using Roamly.Web.Data.Entities;

namespace Roamly.Web.Services.Catalog;

public static class PartnerAccess
{
    public static IQueryable<PartnerProfile> Active(RoamlyDbContext db, DateTime now) =>
        db.PartnerProfiles.Where(profile => profile.ReviewStatus == "Approved" && !profile.Account.IsSuspended &&
            (profile.Account.RoleCode == "Agency" || profile.Account.RoleCode == "Supplier") &&
            (profile.ManualAccessUntilUtc > now ||
                (db.PlanPurchases.Any(plan => plan.AccountId == profile.AccountId && plan.Status == "Paid" &&
                    plan.ChargeKind == "Registration" && plan.PlanCodeNavigation.AudienceRole == profile.Account.RoleCode) &&
                 db.PlanPurchases.Any(plan => plan.AccountId == profile.AccountId && plan.Status == "Paid" &&
                    plan.ChargeKind == "Subscription" && plan.PlanCodeNavigation.AudienceRole == profile.Account.RoleCode &&
                    plan.StartsUtc <= now && plan.EndsUtc > now))));
}
