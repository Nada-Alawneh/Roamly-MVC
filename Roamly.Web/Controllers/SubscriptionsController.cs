using System.Data;
using Microsoft.AspNetCore.Authentication;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Roamly.Web.Data;
using Roamly.Web.Data.Entities;
using Roamly.Web.Services.Payments;

using Roamly.Web.Services.Email;

namespace Roamly.Web.Controllers;

[Authorize(AuthenticationSchemes = "Identity.Application,Roamly.Applicant")]
[AutoValidateAntiforgeryToken]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
[Route("subscriptions")]
public sealed class SubscriptionsController(RoamlyDbContext db, UserManager<RoamlyIdentityUser> users,
    SignInManager<RoamlyIdentityUser> signIn, PaymentEnvironment mode) : Controller
{
    public sealed record Option(string Code, string Name, byte Months, long Price, string Currency, byte Digits);
    public sealed record Page(List<Option> Plans, bool Registered, string? RegistrationCode, string? RegistrationName, long RegistrationFee, string? RegistrationCurrency,
        byte RegistrationDigits, DateTime? ActiveUntil, DateTime? ScheduledUntil, bool Simulation, Guid Intent,
        DateTime? ManualAccessUntilUtc, string Workspace)
    {
        public IReadOnlyList<Payment> Payments { get; init; } = [];
    }
    /// <summary>One paid registration fee or plan, with its invoice.</summary>
    public sealed record Payment(Guid Id, string Name, DateTime PaidUtc, long Amount, string Currency, byte Digits);

    [HttpGet("")]
    public async Task<IActionResult> Index(CancellationToken ct)
    {
        var owner = await Actor(ct);
        if (owner is null) return Forbid();
        var plans = await EligiblePlans(owner.RoleCode).Where(row => !row.IsRegistration && row.PeriodMonths > 0)
            .OrderBy(row => row.PeriodMonths).Select(row => new Option(row.PlanCode, row.DisplayName, row.PeriodMonths!.Value,
                row.PriceMinor, row.CurrencyCode, row.CurrencyCodeNavigation.MinorUnitDigits)).ToListAsync(ct);
        var registration = await EligiblePlans(owner.RoleCode).Where(row => row.IsRegistration)
            .Select(row => new { row.PlanCode, row.DisplayName, row.PriceMinor, row.CurrencyCode, row.CurrencyCodeNavigation.MinorUnitDigits })
            .SingleOrDefaultAsync(ct);
        var purchases = Paid(owner);
        var now = DateTime.UtcNow;
        return View(new Page(plans, await purchases.AnyAsync(row => row.ChargeKind == "Registration", ct),
            registration?.PlanCode, registration?.DisplayName, registration?.PriceMinor ?? 0, registration?.CurrencyCode, registration?.MinorUnitDigits ?? 0,
            await purchases.Where(row => row.ChargeKind == "Subscription" && row.StartsUtc <= now && row.EndsUtc > now)
                .MaxAsync(row => row.EndsUtc, ct),
            await purchases.Where(row => row.ChargeKind == "Subscription" && row.EndsUtc > now).MaxAsync(row => row.EndsUtc, ct),
            mode.IsSimulation(HttpContext), Guid.NewGuid(),
            await db.PartnerProfiles.Where(profile => profile.AccountId == owner.AccountId)
                .Select(profile => profile.ManualAccessUntilUtc).SingleOrDefaultAsync(ct),
            owner.RoleCode == "Agency" ? "/agency" : "/supplier/overview")
        {
            Payments = await purchases.Where(row => row.PaidUtc != null).OrderByDescending(row => row.PaidUtc)
                .Select(row => new Payment(row.PurchaseId, row.PlanCodeNavigation.DisplayName, row.PaidUtc!.Value, row.AmountMinor,
                    row.CurrencyCode, row.CurrencyCodeNavigation.MinorUnitDigits)).ToListAsync(ct)
        });
    }

    // Two separate payments, always in this order: the one-time registration fee, then a monthly or annual plan.
    [HttpPost("")]
    public async Task<IActionResult> Pay(string? planCode, Guid intent, string? scenario, long reviewedTotal, CancellationToken ct)
    {
        if (!mode.IsSimulation(HttpContext)) return NotFound();
        var owner = await Actor(ct);
        if (owner is null) return Forbid();
        if (intent == Guid.Empty || string.IsNullOrWhiteSpace(planCode) || planCode.Length > 32 ||
            scenario is not ("Success" or "Declined" or "Abandoned")) return BadRequest();
        if (scenario != "Success")
        {
            TempData["HostingError"] = scenario == "Declined" ? "The subscription payment was declined." :
                "The subscription payment was not completed.";
            return RedirectToAction(nameof(Index));
        }
        // The lock below already keeps one checkout per account. Wider range locks only made two new partners block each other.
        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.ReadCommitted, ct);
        var lockKey = $"roamly-subscription:{owner.AccountId:N}";
        await db.Database.ExecuteSqlInterpolatedAsync($"""
            DECLARE @result int;
            EXEC @result = sp_getapplock @Resource = {lockKey}, @LockMode = 'Exclusive', @LockOwner = 'Transaction', @LockTimeout = 5000;
            IF @result < 0 THROW 51074, 'Subscription checkout is busy.', 1;
            """, ct);
        var reference = $"demo-subscription-{owner.AccountId:N}-{intent:N}";
        if (await db.PlanPurchases.AnyAsync(row => row.PaymentReference == reference, ct))
        {
            await tx.CommitAsync(ct);
            return RedirectToAction(nameof(Index));
        }
        var plans = EligiblePlans(owner.RoleCode);
        var plan = await plans.SingleOrDefaultAsync(row => row.PlanCode == planCode && (row.IsRegistration || row.PeriodMonths > 0), ct);
        if (plan is null || plan.PriceMinor != reviewedTotal)
        {
            TempData["HostingError"] = "The selected plan or total changed. Review the current price before paying.";
            return RedirectToAction(nameof(Index));
        }
        var purchases = Paid(owner);
        var registered = await purchases.AnyAsync(row => row.ChargeKind == "Registration", ct);
        if (plan.IsRegistration == registered)
        {
            TempData["HostingError"] = registered ? "The registration fee is already paid. Choose your plan." : "Pay the registration fee first.";
            return RedirectToAction(nameof(Index));
        }
        var now = DateTime.UtcNow;
        var paidThrough = plan.IsRegistration ? null : await purchases.Where(row => row.ChargeKind == "Subscription" && row.EndsUtc > now)
            .MaxAsync(row => row.EndsUtc, ct);
        DateTime? start = plan.IsRegistration ? null : paidThrough ?? now;
        var purchaseId = Guid.NewGuid();
        db.PlanPurchases.Add(new PlanPurchase { PurchaseId = purchaseId, AccountId = owner.AccountId, PlanCode = plan.PlanCode,
            ChargeKind = plan.IsRegistration ? "Registration" : "Subscription", Status = "Paid", AmountMinor = plan.PriceMinor,
            CurrencyCode = plan.CurrencyCode, StartsUtc = start, EndsUtc = start?.AddMonths(plan.PeriodMonths!.Value),
            PaymentReference = reference, PaidUtc = now });
        await InvoiceMail.QueueAsync(db, owner.AccountId, "subscription", purchaseId, plan.DisplayName, plan.PriceMinor, plan.CurrencyCode, ct);
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
        if (plan.IsRegistration)
        {
            TempData["HostingNotice"] = "Registration fee paid. Now choose your plan.";
            return RedirectToAction(nameof(Index));
        }
        // The plan is paid, so an applicant session becomes a full one and the workspace opens without another sign-in.
        if (!(await HttpContext.AuthenticateAsync(IdentityConstants.ApplicationScheme)).Succeeded &&
            await users.Users.SingleOrDefaultAsync(row => row.AccountId == owner.AccountId, ct) is { } member)
        {
            await signIn.SignInAsync(member, isPersistent: false);
            await HttpContext.SignOutAsync("Roamly.Applicant");
        }
        TempData["PaidInvoice"] = purchaseId.ToString();
        TempData["PaidRenewal"] = paidThrough is not null;
        return RedirectToAction(nameof(Index));
    }

    private IQueryable<Plan> EligiblePlans(string role) =>
        db.Plans.AsNoTracking().Where(row => row.AudienceRole == role && row.IsActive);

    private IQueryable<PlanPurchase> Paid(Account owner) => db.PlanPurchases.AsNoTracking().Where(row =>
        row.AccountId == owner.AccountId && row.Status == "Paid" && row.PlanCodeNavigation.AudienceRole == owner.RoleCode);

    private async Task<Account?> Actor(CancellationToken ct)
    {
        var full = await HttpContext.AuthenticateAsync(IdentityConstants.ApplicationScheme);
        var principal = full.Principal ?? (await HttpContext.AuthenticateAsync("Roamly.Applicant")).Principal;
        if (principal is null || await users.GetUserAsync(principal) is not { MustChangePassword: false } identity) return null;
        if (!full.Succeeded && (principal.FindFirstValue("roamly-purpose") != "partner-subscription" ||
            principal.FindFirstValue("security-stamp") != await users.GetSecurityStampAsync(identity))) return null;
        var owner = await db.Accounts.AsNoTracking().SingleOrDefaultAsync(row => row.AccountId == identity.AccountId &&
            !row.IsSuspended && (row.RoleCode == "Agency" || row.RoleCode == "Supplier"), ct);
        if (owner is null || (full.Succeeded && !principal.IsInRole(owner.RoleCode)) ||
            !await users.IsInRoleAsync(identity, owner.RoleCode)) return null;
        return await db.AccountReviews.Where(row => row.AccountId == owner.AccountId).OrderByDescending(row => row.CreatedUtc)
            .Select(row => row.Status).FirstOrDefaultAsync(ct) == "Approved" ? owner : null;
    }
}
