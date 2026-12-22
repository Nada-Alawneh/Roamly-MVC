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
public sealed class AccountReviewController(RoamlyDbContext db, UserManager<RoamlyIdentityUser> users, AccountMailService mail) : Controller
{
    public sealed record Entry(string Role, string Name, string Email, Guid? ReviewId, string Status, string? Details, string? Business, string? Registration, DateTime? ManualAccessUntilUtc, string? Reason);

    [HttpGet]
    public async Task<IActionResult> Index(string? role, string? status, string? query, CancellationToken cancellationToken)
    {
        query = query?.Trim();
        if (query?.Length > 120) query = query[..120];
        var accounts = db.Accounts.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(role)) accounts = accounts.Where(account => account.RoleCode == role);
        if (!string.IsNullOrWhiteSpace(query))
            accounts = accounts.Where(account => account.DisplayName.Contains(query) || account.Email.Contains(query) ||
                (account.PartnerProfileAccount != null && account.PartnerProfileAccount.BusinessName.Contains(query)));
        var pendingByRole = await db.Accounts.AsNoTracking()
            .Where(account => account.RoleCode == "Supplier" || account.RoleCode == "Agency" || account.RoleCode == "Host")
            .Where(account => db.AccountReviews.Where(review => review.AccountId == account.AccountId)
                .OrderByDescending(review => review.CreatedUtc).ThenByDescending(review => review.Id)
                .Select(review => review.Status).FirstOrDefault() == "Pending")
            .GroupBy(account => account.RoleCode).Select(group => new { Role = group.Key, Count = group.Count() })
            .ToDictionaryAsync(row => row.Role, row => row.Count, cancellationToken);
        var rows = from account in accounts
                   let review = db.AccountReviews.Where(row => row.AccountId == account.AccountId)
                       .OrderByDescending(row => row.CreatedUtc).ThenByDescending(row => row.Id).FirstOrDefault()
                   select new { Account = account, Review = review, Status = review == null ? "Active" : review.Status };
        ViewData["ReviewRole"] = role;
        ViewData["ReviewStatus"] = status;
        ViewData["ReviewQuery"] = query;
        ViewData["PendingByRole"] = pendingByRole;
        if (!string.IsNullOrEmpty(status)) rows = rows.Where(row => row.Status == status);
        return View(await rows.OrderByDescending(row => row.Status == "Pending").ThenBy(row => row.Account.DisplayName)
            .ThenBy(row => row.Account.AccountId)
            .Select(row => new Entry(row.Account.RoleCode, row.Account.DisplayName, row.Account.Email,
                row.Review == null ? null : row.Review.Id, row.Status,
                row.Review == null ? null : row.Review.ApplicationDetails,
                row.Account.PartnerProfileAccount == null ? null : row.Account.PartnerProfileAccount.BusinessName,
                row.Account.PartnerProfileAccount == null ? null : row.Account.PartnerProfileAccount.RegistrationNumber,
                row.Account.PartnerProfileAccount == null ? null : row.Account.PartnerProfileAccount.ManualAccessUntilUtc,
                row.Review == null ? null : row.Review.Reason)).ToListAsync(cancellationToken));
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
        return RedirectToAction(nameof(Index));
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
            return RedirectToAction(nameof(Index));
        }
        var reviewer = await users.GetUserAsync(User);
        if (reviewer is null) return Forbid();
        var review = await db.AccountReviews.AsNoTracking().SingleOrDefaultAsync(row => row.Id == id, cancellationToken);
        if (review is null) return NotFound();
        var account = await db.Accounts.SingleAsync(row => row.AccountId == review.AccountId, cancellationToken);
        if (account.RoleCode is not ("Supplier" or "Agency" or "Host")) return BadRequest();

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
                return RedirectToAction(nameof(Index));
            if (changed != 1) return Conflict("This application already has a final decision.");
            if (decision != "Clarify")
            {
                await db.PartnerProfiles.Where(row => row.AccountId == account.AccountId)
                    .ExecuteUpdateAsync(set => set.SetProperty(row => row.ReviewStatus, decision)
                        .SetProperty(row => row.ReviewedBy, reviewer.AccountId)
                        .SetProperty(row => row.ReviewedUtc, DateTime.UtcNow)
                        .SetProperty(row => row.ReviewNote, reason), cancellationToken);
            }
            var text = decision switch
            {
                "Approved" => "Your application was approved. Sign in and change your password to open your workspace.",
                "Rejected" => $"Your application was rejected. {reason}",
                _ => $"Roamly needs more information. {reason}"
            };
            var subject = decision switch
            {
                "Approved" => "Your Roamly application is approved",
                "Rejected" => "Decision on your Roamly application",
                _ => "More information needed for your Roamly application"
            };
            mail.Queue(account, $"review:{id}:{Guid.NewGuid():N}", subject, text);
            await db.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        }
        TempData["HostingNotice"] = decision == "Clarify" ? "Clarification requested." : "Application decision saved.";
        return RedirectToAction(nameof(Index));
    }
}
