using System.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Roamly.Web.Data;
using Roamly.Web.Data.Entities;
using Roamly.Web.Services.Payments;

using Roamly.Web.Services.Email;

namespace Roamly.Web.Controllers;

[Authorize(Roles = "Traveler")]
[AutoValidateAntiforgeryToken]
[Route("traveler-plans")]
public sealed class TravelerPlansController(RoamlyDbContext db, UserManager<RoamlyIdentityUser> users, PaymentEnvironment payments) : Controller
{
    public sealed record Checkout(TravelerPlanCatalog.Copy Plan, decimal Price, string Currency, Guid Intent, TravelerPlanCatalog.Status? Status);

    [HttpGet("{code}")]
    [AllowAnonymous]
    public async Task<IActionResult> Index(string code, CancellationToken ct)
    {
        var copy = TravelerPlanCatalog.For(code);
        var plan = await Available(code).Select(row => new { Price = row.PriceMinor / (decimal)Math.Pow(10, row.CurrencyCodeNavigation.MinorUnitDigits), row.CurrencyCode })
            .SingleOrDefaultAsync(ct);
        if (plan is null || copy is null) return NotFound();
        if (User.Identity?.IsAuthenticated != true)
            return LocalRedirect("/travelerDashboard/sign-in.html?next=" + Uri.EscapeDataString("plan-" + code));
        if (!User.IsInRole("Traveler")) return Forbid();
        var owner = await users.GetUserAsync(User);
        return View(new Checkout(copy, plan.Price, plan.CurrencyCode, Guid.NewGuid(),
            owner is null ? null : await TravelerPlanCatalog.StatusAsync(db, owner.AccountId, ct)));
    }

    [HttpPost("{code}")]
    public async Task<IActionResult> Pay(string code, Guid intent, CancellationToken ct)
    {
        if (!payments.IsSimulation(HttpContext)) return NotFound();
        if (intent == Guid.Empty) return BadRequest();
        var actor = await users.GetUserAsync(User);
        if (actor is null || actor.MustChangePassword ||
            !await db.Accounts.AnyAsync(row => row.AccountId == actor.AccountId && row.RoleCode == "Traveler" && !row.IsSuspended, ct))
            return Forbid();
        var plan = await Available(code).SingleOrDefaultAsync(ct);
        if (plan is null) return NotFound();
        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        var lockName = $"roamly-traveler-credit:{actor.AccountId:N}";
        await db.Database.ExecuteSqlInterpolatedAsync($"""
            DECLARE @result int;
            EXEC @result=sp_getapplock @Resource={lockName}, @LockMode='Exclusive', @LockOwner='Transaction', @LockTimeout=5000;
            IF @result < 0 THROW 51076, 'Traveler billing is busy.', 1;
            """, ct);
        var reference = $"demo-subscription-traveler-{actor.AccountId:N}-{intent:N}";
        var purchased = await db.PlanPurchases.Where(row => row.PaymentReference == reference).Select(row => (Guid?)row.PurchaseId).FirstOrDefaultAsync(ct);
        // A single itinerary credit is useless while planning is already unlimited, so it is not sold then.
        if (purchased is null && plan.PeriodMonths is not > 0 && (await TravelerPlanCatalog.StatusAsync(db, actor.AccountId, ct)).Unlimited)
        {
            TempData["HostingNotice"] = "Your plan already includes unlimited itineraries. Nothing was charged.";
            return LocalRedirect("/travelerDashboard/pricing.html#traveler-plans");
        }
        if (purchased is null)
        {
            var now = DateTime.UtcNow;
            DateTime? starts = null;
            if (plan.PeriodMonths is > 0)
                starts = await db.PlanPurchases.Where(row => row.AccountId == actor.AccountId && row.ChargeKind == "Subscription"
                    && row.Status == "Paid" && row.EndsUtc > now).MaxAsync(row => row.EndsUtc, ct) ?? now;
            var purchaseId = Guid.NewGuid();
            purchased = purchaseId;
            db.PlanPurchases.Add(new PlanPurchase
            {
                PurchaseId = purchaseId,
                AccountId = actor.AccountId, PlanCode = plan.PlanCode, Status = "Paid", AmountMinor = plan.PriceMinor,
                CurrencyCode = plan.CurrencyCode, PaymentReference = reference, PaidUtc = now,
                ChargeKind = starts is null ? "TripCredit" : "Subscription", StartsUtc = starts ?? now,
                EndsUtc = starts?.AddMonths(plan.PeriodMonths!.Value), CreditsRemaining = starts is null ? plan.TripCredits : null
            });
            await InvoiceMail.QueueAsync(db, actor.AccountId, "subscription", purchaseId, TravelerPlanCatalog.For(plan.PlanCode)?.Name ?? plan.DisplayName, plan.PriceMinor, plan.CurrencyCode, ct);
            await db.SaveChangesAsync(ct);
        }
        await transaction.CommitAsync(ct);
        TempData["PaidPlan"] = "yes";
        return LocalRedirect($"/billing/subscription/{purchased}");
    }

    private IQueryable<Plan> Available(string code) => db.Plans.AsNoTracking().Where(row => row.PlanCode == code &&
        row.AudienceRole == "Traveler" && row.IsActive && (row.PeriodMonths > 0 || row.TripCredits > 0));
}
