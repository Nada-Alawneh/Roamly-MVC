using Microsoft.EntityFrameworkCore;
using Roamly.Web.Data;

namespace Roamly.Web.Services.Payments;

// One wording for each traveler plan, used by pricing, checkout, invoices and the account. Prices stay in the database.
public static class TravelerPlanCatalog
{
    public sealed record Copy(string Code, string Name, string Tag, string Summary, string Unit, string Validity, string[] Features);

    public static readonly Copy[] All =
    [
        new("traveler-trip", "Single Trip", "Pay once", "For one more trip after your free itinerary.", "one itinerary",
            "No expiry. Used when you save your next itinerary.",
            ["Save 1 more itinerary", "Edit your saved itineraries", "No renewal"]),
        new("traveler-monthly", "Monthly Unlimited", "1 month", "For planning several trips in the same month.", "per month",
            "Valid for 1 month from the start date.",
            ["Unlimited itineraries for 1 month", "Edit your saved itineraries", "No automatic renewal"]),
        new("traveler-annual", "Annual Unlimited", "12 months", "For travelers and families who plan all year.", "per year",
            "Valid for 12 months from the start date.",
            ["Unlimited itineraries for 12 months", "Edit your saved itineraries", "No automatic renewal"])
    ];

    public static Copy? For(string code) => All.FirstOrDefault(plan => plan.Code == code);

    public sealed record Status(bool FreeAvailable, int TripCredits, string? ActivePlan, DateTime? PaidThroughUtc)
    {
        public bool Unlimited => ActivePlan is not null;
    }

    public static async Task<Status> StatusAsync(RoamlyDbContext db, Guid traveler, CancellationToken ct)
    {
        var now = DateTime.UtcNow;
        var paid = db.PlanPurchases.AsNoTracking().Where(row => row.AccountId == traveler && row.Status == "Paid");
        var active = await paid.Where(row => row.ChargeKind == "Subscription" && row.StartsUtc <= now && row.EndsUtc > now)
            .OrderByDescending(row => row.EndsUtc).Select(row => row.PlanCode).FirstOrDefaultAsync(ct);
        return new Status(
            await db.Accounts.AnyAsync(row => row.AccountId == traveler && row.FreePlanUsedUtc == null, ct),
            await paid.Where(row => row.ChargeKind == "TripCredit").SumAsync(row => (int?)row.CreditsRemaining, ct) ?? 0,
            active is null ? null : For(active)?.Name ?? active,
            await paid.Where(row => row.ChargeKind == "Subscription" && row.EndsUtc > now).MaxAsync(row => row.EndsUtc, ct));
    }
}
