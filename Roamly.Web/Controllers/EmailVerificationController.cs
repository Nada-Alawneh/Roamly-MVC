using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using Roamly.Web.Data;
using Roamly.Web.Data.Entities;
using Roamly.Web.Services.Auth;

namespace Roamly.Web.Controllers;

[AutoValidateAntiforgeryToken]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
[Route("account/email")]
public sealed class EmailVerificationController(UserManager<RoamlyIdentityUser> users, RoamlyDbContext db,
    AccountMailService mail) : Controller
{
    public const string CodePurpose = "email-otp";
    public sealed record Page(string Screen, Guid? UserId = null, string? Email = null, bool Failed = false);

    [HttpGet("")]
    public IActionResult Index() => Show("request");

    [HttpPost("")]
    [EnableRateLimiting("password-recovery")]
    public async Task<IActionResult> RequestLink(string? email, CancellationToken ct)
    {
        var address = email?.Trim();
        if (address is not { Length: > 0 and <= 254 } || !new EmailAddressAttribute().IsValid(address))
            return Show("request");
        var user = await users.FindByEmailAsync(address);
        if (user is { EmailConfirmed: false })
        {
            var account = await db.Accounts.SingleOrDefaultAsync(row => row.AccountId == user.AccountId && !row.IsSuspended, ct);
            if (account is not null)
            {
                mail.Queue(account, $"email-verify:{Guid.NewGuid():N}", "Verify your Roamly email",
                    "Confirm that this email address belongs to you.");
                await db.SaveChangesAsync(ct);
            }
        }
        TempData["VerifyEmail"] = address;
        return RedirectToAction(nameof(Requested));
    }

    [HttpGet("requested")]
    public IActionResult Requested() => Show("code", email: TempData["VerifyEmail"] as string);

    [HttpGet("verify")]
    public IActionResult Verify(Guid? userId, bool pending)
    {
        ViewData["Pending"] = pending;
        return Show("code", userId);
    }

    // The emailed code is short, so attempts are rate limited and the code expires after a few minutes.
    [HttpPost("verify")]
    [EnableRateLimiting("email-code")]
    public async Task<IActionResult> Confirm(Guid? userId, string? email, string? code, CancellationToken ct)
    {
        var digits = string.Concat((code ?? "").Where(char.IsDigit).Select(ch => (char)('0' + (int)char.GetNumericValue(ch))));
        var address = email?.Trim();
        var user = userId is Guid id ? await users.FindByIdAsync(id.ToString())
            : address is { Length: > 0 and <= 254 } ? await users.FindByEmailAsync(address) : null;
        if (digits.Length != 6 || user is null ||
            !await db.Accounts.AnyAsync(row => row.AccountId == user.AccountId && !row.IsSuspended, ct) ||
            !await users.VerifyUserTokenAsync(user, TokenOptions.DefaultEmailProvider, CodePurpose, digits))
            return Show("code", userId, address, failed: true);
        user.EmailConfirmed = true;
        return (await users.UpdateAsync(user)).Succeeded ? RedirectToAction(nameof(Complete)) : Show("code", userId, address, failed: true);
    }

    [HttpGet("complete")]
    public IActionResult Complete() => Show("complete");

    private ViewResult Show(string screen, Guid? userId = null, string? email = null, bool failed = false)
    {
        Response.Headers["Referrer-Policy"] = "no-referrer";
        return View("Index", new Page(screen, userId, email, failed));
    }
}
