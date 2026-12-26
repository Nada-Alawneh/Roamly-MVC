using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using Roamly.Web.Data;
using Roamly.Web.Data.Entities;
using Roamly.Web.Services.Auth;

namespace Roamly.Web.Controllers;

[Route("account/session")]
public sealed class AccountSessionController(
    UserManager<RoamlyIdentityUser> users,
    SignInManager<RoamlyIdentityUser> signIn,
    RoamlyDbContext database,
    EmailCodeService codes,
    AccountMailService mail,
    AccountMailSignal outbox,
    IWebHostEnvironment environment,
    IConfiguration configuration) : ControllerBase
{
    private const string ApplicantScheme = "Roamly.Applicant";
    private const string NewPasswordPurpose = "new-password";

    public sealed record LoginInput(string? Email, string? Password, bool Remember, string? QuickRole = null);
    public sealed record CodeRequest(string? Email, string? Password);
    public sealed record NewPasswordInput(string? Password, bool Remember);
    public sealed record CodeInput(string? Email, string? Code, bool Remember);

    public static bool CanUseQuickSignIn(HttpContext context, IWebHostEnvironment environment) =>
        environment.IsDevelopment() && context.Request.Host.Host == "localhost" &&
        context.Connection.RemoteIpAddress is { } address &&
        System.Net.IPAddress.IsLoopback(address.IsIPv4MappedToIPv6 ? address.MapToIPv4() : address);

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Login([FromBody] LoginInput input, CancellationToken cancellationToken)
    {
        var quickRole = input?.QuickRole;
        if (quickRole is not null)
        {
            if (!CanUseQuickSignIn(HttpContext, environment) ||
                quickRole is not ("Admin" or "Traveler" or "Supplier" or "Agency" or "Host"))
                return NotFound();
            var account = configuration.GetSection($"LocalSignIn:{quickRole}");
            input = new LoginInput(account["Email"], account["Password"], false);
        }
        if (input is null || string.IsNullOrEmpty(input.Password) || input.Password.Length > 128) return Unauthorized();
        if (await Member(input.Email, cancellationToken) is not var (user, profile))
            return await OwnsSuspendedAccount(input, cancellationToken)
                ? StatusCode(403, new { message = "This account is suspended. Write to us from the contact page to ask about it." })
                : Unauthorized();
        if (quickRole is not null && profile.RoleCode != quickRole) return Unauthorized();

        var password = await signIn.CheckPasswordSignInAsync(user, input.Password, lockoutOnFailure: true);
        if (password.IsLockedOut)
            return StatusCode(429, new { message = "Too many attempts. Wait a few minutes and try again." });
        if (!password.Succeeded) return Unauthorized();
        if (!user.EmailConfirmed)
        {
            await SendCode(profile, cancellationToken);
            return Ok(new { state = "verifyEmail", email = profile.Email });
        }
        return await Enter(user, profile, input.Remember, cancellationToken);
    }

    // The answer never says whether the address has an account. An unconfirmed account also needs its password here,
    // so nobody can confirm an account that a stranger opened with their address by asking for a sign-in code.
    [HttpPost("code/request")]
    [ValidateAntiForgeryToken]
    [EnableRateLimiting("password-recovery")]
    public async Task<IActionResult> RequestCode([FromBody] CodeRequest input, CancellationToken cancellationToken)
    {
        if (input?.Email?.Trim() is not { Length: > 0 and <= 254 } address || !new EmailAddressAttribute().IsValid(address))
            return BadRequest(new { message = "Enter a valid email address." });
        if (await Member(address, cancellationToken) is var (user, profile) &&
            (user.EmailConfirmed || (input.Password is { Length: > 0 and <= 128 } &&
                (await signIn.CheckPasswordSignInAsync(user, input.Password, lockoutOnFailure: true)).Succeeded)))
            await SendCode(profile, cancellationToken);
        return Ok(new { state = "codeSent" });
    }

    [HttpPost("code")]
    [ValidateAntiForgeryToken]
    [EnableRateLimiting("email-code")]
    public async Task<IActionResult> UseCode([FromBody] CodeInput input, CancellationToken cancellationToken)
    {
        // Arabic keyboards type ٠-٩, so every decimal digit is read by its value.
        var digits = string.Concat((input?.Code ?? "").Where(char.IsDigit).Select(ch => (char)('0' + (int)char.GetNumericValue(ch))));
        var wrong = BadRequest(new { message = "That code is not correct. Check the latest email and try again." });
        if (digits.Length != 6 || await Member(input!.Email, cancellationToken) is not var (user, profile)) return wrong;
        switch (await codes.RedeemAsync(user, digits))
        {
            case EmailCodeService.Result.Wrong: return wrong;
            case EmailCodeService.Result.Expired: return BadRequest(new { message = "This code has expired. Request a new one." });
        }

        if (!user.EmailConfirmed)
        {
            user.EmailConfirmed = true;
            if (profile.RoleCode == "Traveler") mail.QueueWelcome(profile);
            else if (await LatestReview(profile.AccountId, cancellationToken) is { Status: "Pending" } review)
            {
                mail.QueueApplicationReceived(profile);
                foreach (var admin in await database.Accounts.Where(row => row.RoleCode == "Admin" && !row.IsSuspended)
                             .Select(row => row.AccountId).ToListAsync(cancellationToken))
                    mail.InApp(admin, $"application:{review.Id}", "New partner application to review",
                        "/admin/account-reviews?status=Pending");
            }
            // The confirmed address and its emails are saved together.
            if (!(await users.UpdateAsync(user)).Succeeded) return wrong;
            outbox.Wake();
        }
        return await Enter(user, profile, input.Remember, cancellationToken);
    }

    // Only the short session that Enter opens for an approved partner reaches this step.
    [HttpPost("new-password")]
    [ValidateAntiForgeryToken]
    [EnableRateLimiting("email-code")]
    public async Task<IActionResult> ChooseNewPassword([FromBody] NewPasswordInput input, CancellationToken cancellationToken)
    {
        var principal = (await HttpContext.AuthenticateAsync(ApplicantScheme)).Principal;
        if (principal?.FindFirstValue("roamly-purpose") != NewPasswordPurpose ||
            await users.GetUserAsync(principal) is not { MustChangePassword: true } signedIn ||
            principal.FindFirstValue("security-stamp") != await users.GetSecurityStampAsync(signedIn) ||
            await Member(signedIn.Email, cancellationToken) is not var (user, profile))
            return BadRequest(new { message = "This step has expired. Sign in again to continue." });
        if (input?.Password is not { Length: >= 6 and <= 128 } password)
            return BadRequest(new { message = "Use at least 6 characters with upper and lower case letters, a number and a symbol." });
        if (await users.CheckPasswordAsync(user, password))
            return BadRequest(new { message = "Choose a password different from the current one." });

        user.MustChangePassword = false;
        var changed = await users.ResetPasswordAsync(user, await users.GeneratePasswordResetTokenAsync(user), password);
        if (!changed.Succeeded)
            return BadRequest(new { message = "Use at least 6 characters with upper and lower case letters, a number and a symbol." });
        mail.QueuePasswordChanged(profile);
        await database.SaveChangesAsync(cancellationToken);
        outbox.Wake();
        return await Enter(user, profile, input.Remember, cancellationToken);
    }

    // Older emails link to these addresses. The code now has one place: the sign-in page.
    [HttpGet("/account/email")]
    [HttpGet("/account/email/{step}")]
    public IActionResult CodePage() => LocalRedirect("/sign-in?step=code");

    [HttpPost("logout")]
    [HttpPost("/account/sign-out")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        await signIn.SignOutAsync();
        await HttpContext.SignOutAsync(ApplicantScheme);
        return Request.Path == "/account/sign-out" ? LocalRedirect("/sign-in") : NoContent();
    }

    private async Task<(RoamlyIdentityUser User, Account Profile)?> Member(string? email, CancellationToken ct)
    {
        if (email?.Trim() is not { Length: > 0 and <= 254 } address || await users.FindByEmailAsync(address) is not { } user) return null;
        var profile = await database.Accounts.AsNoTracking().SingleOrDefaultAsync(row => row.AccountId == user.AccountId, ct);
        return profile is null || profile.IsSuspended || !await users.IsInRoleAsync(user, profile.RoleCode) ? null : (user, profile);
    }

    // Only someone who knows the password is told that the account is suspended.
    private async Task<bool> OwnsSuspendedAccount(LoginInput input, CancellationToken ct) =>
        input.Email?.Trim() is { Length: > 0 and <= 254 } address && await users.FindByEmailAsync(address) is { } user &&
        await database.Accounts.AnyAsync(row => row.AccountId == user.AccountId && row.IsSuspended, ct) &&
        (await signIn.CheckPasswordSignInAsync(user, input.Password!, lockoutOnFailure: true)).Succeeded;

    private Task<AccountReview?> LatestReview(Guid accountId, CancellationToken ct) => database.AccountReviews.AsNoTracking()
        .Where(row => row.AccountId == accountId).OrderByDescending(row => row.CreatedUtc).ThenByDescending(row => row.Id)
        .FirstOrDefaultAsync(ct);

    private async Task SendCode(Account profile, CancellationToken ct)
    {
        if (!await codes.QueueAsync(profile, ct)) return;
        await database.SaveChangesAsync(ct);
        outbox.Wake();
    }

    // The person has proved who they are and owns the email. What opens now depends on the role:
    // Traveler and Admin enter directly. Host needs approval and a new password.
    // Supplier and Agency then pay the registration fee and a first plan on /subscriptions.
    private async Task<IActionResult> Enter(RoamlyIdentityUser user, Account profile, bool remember, CancellationToken ct)
    {
        var role = profile.RoleCode.ToLowerInvariant();
        await signIn.SignOutAsync();
        await HttpContext.SignOutAsync(ApplicantScheme);

        var review = profile.RoleCode is "Admin" or "Traveler" ? null : await LatestReview(profile.AccountId, ct);
        if (profile.RoleCode is not ("Admin" or "Traveler") && review?.Status != "Approved")
        {
            var pending = review?.Status == "Pending";
            if (pending) await SignInApplicant(user);
            return Ok(new { state = review?.Status == "Rejected" ? "rejected" : "pending", role, note = review?.Reason, canMessage = pending });
        }

        // First sign-in after approval: a new password comes before any payment or workspace.
        if (user.MustChangePassword)
        {
            await SignInApplicant(user, NewPasswordPurpose);
            return Ok(new { state = "changePassword", role });
        }

        if (profile.RoleCode is "Supplier" or "Agency" &&
            !await database.PlanPurchases.AnyAsync(row => row.AccountId == profile.AccountId && row.Status == "Paid" &&
                row.ChargeKind == "Subscription", ct) &&
            !await database.PartnerProfiles.AnyAsync(row => row.AccountId == profile.AccountId && row.ManualAccessUntilUtc != null, ct))
        {
            await SignInApplicant(user, "partner-subscription");
            return Ok(new { state = "subscriptionRequired", role });
        }

        await users.ResetAccessFailedCountAsync(user);
        await signIn.SignInAsync(user, remember);
        return Ok(new
        {
            id = profile.AccountId, email = profile.Email, name = profile.DisplayName, role,
            supplierStatus = role == "supplier" ? "approved" : null,
            requiresSupplierSubscription = role == "supplier",
            agencyStatus = role == "agency" ? "approved" : null
        });
    }

    private async Task SignInApplicant(RoamlyIdentityUser user, string? purpose = null)
    {
        List<Claim> claims = [new(ClaimTypes.NameIdentifier, user.Id.ToString()), new("security-stamp", await users.GetSecurityStampAsync(user))];
        if (purpose is not null) claims.Add(new("roamly-purpose", purpose));
        await HttpContext.SignInAsync(ApplicantScheme, new ClaimsPrincipal(new ClaimsIdentity(claims, ApplicantScheme)));
    }
}
