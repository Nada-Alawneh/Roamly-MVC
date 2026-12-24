using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Roamly.Web.Data;
using Roamly.Web.Data.Entities;
using Roamly.Web.Services.Auth;

namespace Roamly.Web.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = "Admin")]
[Route("adminDashboard/account-reviews")]
public sealed class AccountReviewController(RoamlyDbContext db, UserManager<RoamlyIdentityUser> users, AccountMailService mail,
    AccountMailSignal outbox) : Controller
{
    public sealed record Entry(string Role, string Name, string Email, Guid? ReviewId, string Status, string? Details, string? Business, string? Registration, DateTime? ManualAccessUntilUtc, string? Reason, bool EmailConfirmed,
        Guid AccountId, string? Photo, string? Phone, HostPart? Host, bool Suspended, DateTime Joined);
    public sealed record AccountList(IReadOnlyList<Entry> Rows, int Total, IReadOnlyDictionary<string, int> Roles, IReadOnlyDictionary<string, int> Statuses);
    public sealed record HostPart(string? Area, string? AreaArabic, string? Town, string? Dishes, string? Notes);

    [HttpGet]
    public async Task<IActionResult> Index(string? role, string? status, string? query, CancellationToken cancellationToken)
    {
        query = query?.Trim();
        if (query?.Length > 120) query = query[..120];
        var everyone = await Load(db.Accounts.AsNoTracking(), cancellationToken);
        var rows = everyone.Where(row => (string.IsNullOrEmpty(role) || row.Role == role) &&
            (string.IsNullOrEmpty(status) || row.Status == status) &&
            (string.IsNullOrEmpty(query) || Has(row.Name) || Has(row.Email) || Has(row.Business)));
        ViewData["ReviewRole"] = role;
        ViewData["ReviewStatus"] = status;
        ViewData["ReviewQuery"] = query;
        return View(new AccountList(rows.OrderByDescending(row => row.Status == "Pending").ThenBy(row => row.Role).ThenBy(row => row.Name).ToList(),
            everyone.Count, everyone.GroupBy(row => row.Role).ToDictionary(group => group.Key, group => group.Count()),
            everyone.GroupBy(row => row.Status).ToDictionary(group => group.Key, group => group.Count())));

        bool Has(string? text) => text?.Contains(query!, StringComparison.OrdinalIgnoreCase) == true;
    }

    [HttpGet("{accountId:guid}")]
    public async Task<IActionResult> Account(Guid accountId, CancellationToken cancellationToken) =>
        (await Load(db.Accounts.AsNoTracking().Where(row => row.AccountId == accountId), cancellationToken)).SingleOrDefault() is { } entry
            ? View(entry) : NotFound();

    // One status per account: a suspension hides whatever the application said before it.
    private Task<List<Entry>> Load(IQueryable<Account> accounts, CancellationToken ct) =>
        (from account in accounts
         let review = db.AccountReviews.Where(row => row.AccountId == account.AccountId)
             .OrderByDescending(row => row.CreatedUtc).ThenByDescending(row => row.Id).FirstOrDefault()
         let confirmed = db.Users.Any(user => user.AccountId == account.AccountId && user.EmailConfirmed)
         select new Entry(account.RoleCode, account.DisplayName, account.Email, review == null ? null : review.Id,
             account.IsSuspended ? "Suspended" : !confirmed && (review == null || review.Status == "Pending") ? "Unconfirmed" : review == null ? "Active" : review.Status,
             review == null ? null : review.ApplicationDetails,
             account.PartnerProfileAccount == null ? null : account.PartnerProfileAccount.BusinessName,
             account.PartnerProfileAccount == null ? null : account.PartnerProfileAccount.RegistrationNumber,
             account.PartnerProfileAccount == null ? null : account.PartnerProfileAccount.ManualAccessUntilUtc,
             review == null ? null : review.Reason, confirmed, account.AccountId, account.AvatarStorageKey,
             account.PartnerProfileAccount != null ? account.PartnerProfileAccount.ContactPhone : account.Phone,
             db.LocalHostProfiles.Where(profile => profile.Id == account.AccountId).Select(profile => new HostPart(
                 db.Places.Where(place => place.PlaceId == profile.PlaceId).Select(place => place.EnglishName).FirstOrDefault(),
                 db.Places.Where(place => place.PlaceId == profile.PlaceId).Select(place => place.ArabicName).FirstOrDefault(),
                 account.HomeLocation, profile.TraditionalDishes, profile.ProfileNotes)).FirstOrDefault(),
             account.IsSuspended, account.CreatedUtc)).ToListAsync(ct);

    [HttpPost("suspension")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Suspension(Guid accountId, bool suspend, string? reason, CancellationToken ct)
    {
        reason = reason?.Trim();
        var account = await db.Accounts.SingleOrDefaultAsync(row => row.AccountId == accountId, ct);
        if (account is null) return NotFound();
        if (account.RoleCode == "Admin") return BadRequest();
        if (suspend && (string.IsNullOrWhiteSpace(reason) || reason.Length > 500))
        {
            TempData["HostingError"] = "Write the reason for the suspension. The account holder receives it.";
            return RedirectToAction(nameof(Account), new { accountId });
        }
        if (account.IsSuspended != suspend)
        {
            account.IsSuspended = suspend;
            mail.QueueSuspension(account, suspend, reason);
            await db.SaveChangesAsync(ct);
            // Open sessions end with the next request.
            if (suspend && await users.Users.SingleOrDefaultAsync(row => row.AccountId == accountId, ct) is { } identity)
                await users.UpdateSecurityStampAsync(identity);
            outbox.Wake();
        }
        TempData["HostingNotice"] = suspend ? "Account suspended. Its offers are hidden until you reactivate it." : "Account reactivated.";
        return RedirectToAction(nameof(Account), new { accountId });
    }

    [HttpPost("partner-access")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> GrantPartnerAccess(Guid reviewId, int months, CancellationToken ct)
    {
        if (months is not (1 or 12)) return BadRequest();
        var reviewer = await users.GetUserAsync(User);
        if (reviewer is null) return Forbid();
        var until = DateTime.UtcNow.Date.AddMonths(months);
        var updated = await db.PartnerProfiles.Where(profile =>
                profile.ReviewStatus == "Approved" && !profile.Account.IsSuspended &&
                (profile.Account.RoleCode == "Supplier" || profile.Account.RoleCode == "Agency") &&
                db.AccountReviews.Where(review => review.AccountId == profile.AccountId)
                    .OrderByDescending(review => review.CreatedUtc).ThenByDescending(review => review.Id)
                    .Select(review => (Guid?)review.Id).FirstOrDefault() == reviewId)
            .ExecuteUpdateAsync(set => set.SetProperty(profile => profile.ManualAccessUntilUtc,
                    profile => profile.ManualAccessUntilUtc > until ? profile.ManualAccessUntilUtc : until)
                .SetProperty(profile => profile.ManualAccessGrantedById, reviewer.AccountId), ct);
        if (updated == 0) return NotFound();
        TempData["HostingNotice"] = "Partner access granted. No payment was collected.";
        var partner = await db.AccountReviews.Where(row => row.Id == reviewId).Select(row => row.AccountId).SingleAsync(ct);
        return RedirectToAction(nameof(Account), new { accountId = partner });
    }

    [HttpPost("decision")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Decide(Guid id, string decision, string? reason, CancellationToken cancellationToken)
    {
        reason = reason?.Trim();
        if (decision is not ("Approved" or "Rejected" or "Clarify") || reason?.Length > 500 ||
            (decision is "Rejected" or "Clarify" && string.IsNullOrWhiteSpace(reason)))
        {
            TempData["HostingError"] = "Enter a reason before rejecting an application or requesting clarification.";
            return await Back(id, cancellationToken);
        }
        var reviewer = await users.GetUserAsync(User);
        if (reviewer is null) return Forbid();
        var review = await db.AccountReviews.AsNoTracking().SingleOrDefaultAsync(row => row.Id == id, cancellationToken);
        if (review is null) return NotFound();
        var account = await db.Accounts.SingleAsync(row => row.AccountId == review.AccountId, cancellationToken);
        if (account.RoleCode is not ("Supplier" or "Agency" or "Host")) return BadRequest();
        if (!await db.Users.AnyAsync(user => user.AccountId == account.AccountId && user.EmailConfirmed, cancellationToken))
        {
            TempData["HostingError"] = "This applicant has not confirmed their email yet.";
            return RedirectToAction(nameof(Account), new { accountId = account.AccountId });
        }

        await using (var transaction = await db.Database.BeginTransactionAsync(cancellationToken))
        {
            var pending = db.AccountReviews.Where(row => row.Id == id && row.Status == "Pending");
            var changed = decision == "Clarify"
                ? await pending.Where(row => row.Reason != reason).ExecuteUpdateAsync(set => set.SetProperty(row => row.Reason, reason), cancellationToken)
                : await pending.ExecuteUpdateAsync(set => set.SetProperty(row => row.Status, decision)
                    .SetProperty(row => row.Reason, reason).SetProperty(row => row.ReviewerId, reviewer.AccountId)
                    .SetProperty(row => row.DecidedUtc, DateTime.UtcNow), cancellationToken);
            if (changed == 0 && decision == "Clarify" &&
                await pending.AnyAsync(row => row.Reason == reason, cancellationToken))
                return RedirectToAction(nameof(Account), new { accountId = account.AccountId });
            if (changed != 1) return Conflict("This application already has a final decision.");
            if (decision != "Clarify")
            {
                await db.PartnerProfiles.Where(row => row.AccountId == account.AccountId)
                    .ExecuteUpdateAsync(set => set.SetProperty(row => row.ReviewStatus, decision)
                        .SetProperty(row => row.ReviewedBy, reviewer.AccountId)
                        .SetProperty(row => row.ReviewedUtc, DateTime.UtcNow)
                        .SetProperty(row => row.ReviewNote, reason), cancellationToken);
            }
            mail.QueueDecision(account, id, decision, reason);
            await db.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        }
        outbox.Wake();
        TempData["HostingNotice"] = decision == "Clarify" ? "Clarification requested." : "Application decision saved.";
        return RedirectToAction(nameof(Account), new { accountId = account.AccountId });
    }

    private async Task<IActionResult> Back(Guid reviewId, CancellationToken ct) =>
        await db.AccountReviews.Where(row => row.Id == reviewId).Select(row => (Guid?)row.AccountId).SingleOrDefaultAsync(ct) is Guid accountId
            ? RedirectToAction(nameof(Account), new { accountId }) : RedirectToAction(nameof(Index));
}
