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
    public sealed record Entry(string Role, string Name, string Email, Guid? ReviewId, string Status, string? Details, string? Business, string? Registration);

    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        var rows = await db.Accounts.AsNoTracking().OrderByDescending(account => account.CreatedUtc)
            .Select(account => new Entry(account.RoleCode, account.DisplayName, account.Email,
                db.AccountReviews.Where(r => r.AccountId == account.AccountId).OrderByDescending(r => r.CreatedUtc).Select(r => (Guid?)r.Id).FirstOrDefault(),
                db.AccountReviews.Where(r => r.AccountId == account.AccountId).OrderByDescending(r => r.CreatedUtc).Select(r => r.Status).FirstOrDefault() ?? "Active",
                db.AccountReviews.Where(r => r.AccountId == account.AccountId).OrderByDescending(r => r.CreatedUtc).Select(r => r.ApplicationDetails).FirstOrDefault(),
                account.PartnerProfileAccount == null ? null : account.PartnerProfileAccount.BusinessName,
                account.PartnerProfileAccount == null ? null : account.PartnerProfileAccount.RegistrationNumber))
            .ToListAsync(cancellationToken);
        return View(rows);
    }

    [HttpPost("decision")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Decide(Guid id, string decision, string? reason, CancellationToken cancellationToken)
    {
        reason = reason?.Trim();
        if (decision is not ("Approved" or "Rejected" or "Clarify") || reason?.Length > 500 ||
            (decision is "Rejected" or "Clarify" && string.IsNullOrWhiteSpace(reason)))
            return BadRequest("A reason is required for rejection or a clarification request.");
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
        return RedirectToAction(nameof(Index));
    }
}
