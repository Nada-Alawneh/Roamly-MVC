using System.ComponentModel.DataAnnotations;
using System.Text;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.EntityFrameworkCore;
using Roamly.Web.Data;
using Roamly.Web.Data.Entities;
using Roamly.Web.Services.Auth;

namespace Roamly.Web.Controllers;

[Route("account/password")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class PasswordRecoveryController(UserManager<RoamlyIdentityUser> users, RoamlyDbContext db,
    AccountMailService mail, AccountMailSignal outbox) : Controller
{
    public sealed record RecoveryPage(string Screen, Guid? UserId = null, string? Code = null);

    [HttpGet("forgot")]
    public IActionResult Forgot() => Page("forgot");

    [HttpPost("forgot")]
    [ValidateAntiForgeryToken]
    [EnableRateLimiting("password-recovery")]
    public async Task<IActionResult> RequestReset(string? email, CancellationToken cancellationToken)
    {
        var address = email?.Trim();
        if (address is not { Length: > 0 and <= 254 } || !new EmailAddressAttribute().IsValid(address))
        {
            ModelState.AddModelError("", "Enter a valid email address.");
            return Page("forgot");
        }

        var user = await users.FindByEmailAsync(address);
        if (user is not null)
        {
            var account = await db.Accounts.SingleOrDefaultAsync(
                account => account.AccountId == user.AccountId && !account.IsSuspended, cancellationToken);
            if (account is not null)
            {
                mail.QueuePasswordReset(account);
                await db.SaveChangesAsync(cancellationToken);
                outbox.Wake();
            }
        }
        return RedirectToAction(nameof(Requested));
    }

    [HttpGet("requested")]
    public IActionResult Requested() => Page("requested");

    [HttpGet("reset")]
    public IActionResult Reset(Guid? userId, string? code) =>
        userId is null || string.IsNullOrWhiteSpace(code) || code.Length > 2048 ? Page("invalid") : Page("reset", userId, code);

    [HttpPost("reset")]
    [ValidateAntiForgeryToken]
    [EnableRateLimiting("password-recovery")]
    public async Task<IActionResult> SetPassword(Guid userId, string? code, string? password, string? confirmPassword,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(code) || code.Length > 2048) return Page("invalid");
        string token;
        try { token = Encoding.UTF8.GetString(WebEncoders.Base64UrlDecode(code)); }
        catch (FormatException) { return Page("invalid"); }

        if (password is not { Length: >= 6 and <= 128 } || password != confirmPassword)
        {
            ModelState.AddModelError("", "Enter matching passwords between 6 and 128 characters.");
            return Page("reset", userId, code);
        }

        var user = await users.FindByIdAsync(userId.ToString());
        var account = user is null ? null : await db.Accounts.AsNoTracking().SingleOrDefaultAsync(
            row => row.AccountId == user.AccountId && !row.IsSuspended, cancellationToken);
        if (user is null || account is null) return Page("invalid");

        var result = await users.ResetPasswordAsync(user, token, password);
        if (result.Succeeded)
        {
            // A new password also ends a lockout. The next sign-in still confirms the email when that step is open.
            await users.SetLockoutEndDateAsync(user, null);
            await users.ResetAccessFailedCountAsync(user);
            // An approved partner who has just chosen a new password here is not asked for another one.
            if (user.MustChangePassword && await db.AccountReviews.Where(row => row.AccountId == account.AccountId)
                    .OrderByDescending(row => row.CreatedUtc).ThenByDescending(row => row.Id)
                    .Select(row => row.Status).FirstOrDefaultAsync(cancellationToken) == "Approved")
            {
                user.MustChangePassword = false;
                await users.UpdateAsync(user);
            }
            mail.QueuePasswordChanged(account);
            await db.SaveChangesAsync(cancellationToken);
            outbox.Wake();
            return RedirectToAction(nameof(Complete));
        }
        if (result.Errors.Any(error => error.Code is "InvalidToken" or "ConcurrencyFailure")) return Page("invalid");

        foreach (var error in result.Errors) ModelState.AddModelError("", error.Description);
        return Page("reset", userId, code);
    }

    [HttpGet("complete")]
    public IActionResult Complete() => Page("complete");

    private ViewResult Page(string screen, Guid? userId = null, string? code = null)
    {
        Response.Headers["Referrer-Policy"] = "no-referrer";
        return View("Recovery", new RecoveryPage(screen, userId, code));
    }
}
