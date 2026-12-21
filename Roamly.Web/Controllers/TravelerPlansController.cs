using System.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Roamly.Web.Data;
using Roamly.Web.Data.Entities;
using Roamly.Web.Services.Payments;

namespace Roamly.Web.Controllers;

[Authorize(Roles = "Traveler")]
[AutoValidateAntiforgeryToken]
[Route("traveler-plans")]
public sealed class TravelerPlansController(RoamlyDbContext db, UserManager<RoamlyIdentityUser> users, PaymentEnvironment payments) : Controller
{
    public sealed record Checkout(string Name, string Code, decimal Price, string Currency, Guid Intent);

    [HttpGet("{code}")]
    [AllowAnonymous]
    public async Task<IActionResult> Index(string code, CancellationToken ct)
    {
        var plan = await Available(code).Select(row => new Checkout(row.DisplayName, row.PlanCode,
            row.PriceMinor / (decimal)Math.Pow(10, row.CurrencyCodeNavigation.MinorUnitDigits), row.CurrencyCode, Guid.NewGuid())).SingleOrDefaultAsync(ct);
        if (plan is null) return NotFound();
        if (User.Identity?.IsAuthenticated != true)
            return LocalRedirect("/travelerDashboard/sign-in.html?next=" + Uri.EscapeDataString("plan-" + code));
        if (!User.IsInRole("Traveler")) return Forbid();
        return View(plan);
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
        if (!await db.PlanPurchases.AnyAsync(row => row.PaymentReference == reference, ct))
        {
            var now = DateTime.UtcNow;
            DateTime? starts = null;
            if (plan.PeriodMonths is > 0)
                starts = await db.PlanPurchases.Where(row => row.AccountId == actor.AccountId && row.ChargeKind == "Subscription"
                    && row.Status == "Paid" && row.EndsUtc > now).MaxAsync(row => row.EndsUtc, ct) ?? now;
            db.PlanPurchases.Add(new PlanPurchase
            {
                AccountId = actor.AccountId, PlanCode = plan.PlanCode, Status = "Paid", AmountMinor = plan.PriceMinor,
                CurrencyCode = plan.CurrencyCode, PaymentReference = reference, PaidUtc = now,
                ChargeKind = starts is null ? "TripCredit" : "Subscription", StartsUtc = starts ?? now,
                EndsUtc = starts?.AddMonths(plan.PeriodMonths!.Value), CreditsRemaining = starts is null ? plan.TripCredits : null
            });
            await db.SaveChangesAsync(ct);
        }
        await transaction.CommitAsync(ct);
        return LocalRedirect("/billing?type=subscription");
    }

    private IQueryable<Plan> Available(string code) => db.Plans.AsNoTracking().Where(row => row.PlanCode == code &&
        row.AudienceRole == "Traveler" && row.IsActive && (row.PeriodMonths > 0 || row.TripCredits > 0));
}
