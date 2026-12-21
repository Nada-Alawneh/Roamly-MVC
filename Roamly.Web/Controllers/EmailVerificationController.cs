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

[AutoValidateAntiforgeryToken]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
[Route("account/email")]
public sealed class EmailVerificationController(UserManager<RoamlyIdentityUser> users, RoamlyDbContext db,
    AccountMailService mail) : Controller
{
    public sealed record Page(string Screen, Guid? UserId = null, string? Code = null);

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
        return RedirectToAction(nameof(Requested));
    }

    [HttpGet("requested")]
    public IActionResult Requested() => Show("requested");

    [HttpGet("verify")]
    public IActionResult Verify(Guid? userId, string? code) =>
        userId is null || code is not { Length: > 0 and <= 2048 } ? Show("invalid") : Show("verify", userId, code);

    [HttpPost("verify")]
    [EnableRateLimiting("password-recovery")]
    public async Task<IActionResult> Confirm(Guid userId, string? code, CancellationToken ct)
    {
        if (code is not { Length: > 0 and <= 2048 }) return Show("invalid");
        string token;
        try { token = Encoding.UTF8.GetString(WebEncoders.Base64UrlDecode(code)); }
        catch (FormatException) { return Show("invalid"); }
        var user = await users.FindByIdAsync(userId.ToString());
        if (user is null || !await db.Accounts.AnyAsync(row => row.AccountId == user.AccountId && !row.IsSuspended, ct))
            return Show("invalid");
        var result = await users.ConfirmEmailAsync(user, token);
        return result.Succeeded ? RedirectToAction(nameof(Complete)) : Show("invalid");
    }

    [HttpGet("complete")]
    public IActionResult Complete() => Show("complete");

    private ViewResult Show(string screen, Guid? userId = null, string? code = null)
    {
        Response.Headers["Referrer-Policy"] = "no-referrer";
        return View("Index", new Page(screen, userId, code));
    }
}
