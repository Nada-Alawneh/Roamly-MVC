using Microsoft.AspNetCore.Authentication;
using System.Security.Claims;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Roamly.Web.Data;
using Roamly.Web.Data.Entities;

using Roamly.Web.Services.Catalog;

namespace Roamly.Web.Controllers;

[Route("account/session")]
public sealed class AccountSessionController(
    UserManager<RoamlyIdentityUser> users,
    SignInManager<RoamlyIdentityUser> signIn,
    RoamlyDbContext database,
    IWebHostEnvironment environment,
    IConfiguration configuration) : ControllerBase
{
    public sealed record LoginInput(string? Email, string? Password, bool Remember, string? NewPassword = null, string? QuickRole = null);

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
        if (input is null || string.IsNullOrWhiteSpace(input.Email) || input.Email.Length > 254 || string.IsNullOrEmpty(input.Password) || input.Password.Length > 128 || input.NewPassword?.Length > 128) return Unauthorized();
        var user = await users.FindByEmailAsync(input.Email.Trim());
        if (user is null) return Unauthorized();
        var profile = await database.Accounts.AsNoTracking()
            .SingleOrDefaultAsync(row => row.AccountId == user.AccountId, cancellationToken);
        if (profile is null || profile.IsSuspended || !await users.IsInRoleAsync(user, profile.RoleCode)) return Unauthorized();
        if (quickRole is not null && (profile.RoleCode != quickRole || user.MustChangePassword)) return Unauthorized();
        var review = await database.AccountReviews.AsNoTracking()
            .Where(row => row.AccountId == profile.AccountId)
            .OrderByDescending(row => row.CreatedUtc).FirstOrDefaultAsync(cancellationToken);
        var approved = profile.RoleCode is "Admin" or "Traveler" || review?.Status == "Approved";
        var passwordForSignIn = input.Password;
        if (!approved || user.MustChangePassword)
        {
            var verified = await signIn.CheckPasswordSignInAsync(user, input.Password, lockoutOnFailure: true);
            if (!verified.Succeeded) return Unauthorized();
            if (!approved)
            {
                var canMessage = review?.Status == "Pending";
                await signIn.SignOutAsync();
                await HttpContext.SignOutAsync("Roamly.Applicant");
                if (canMessage)
                    await HttpContext.SignInAsync("Roamly.Applicant", new ClaimsPrincipal(new ClaimsIdentity(
                        [new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
                         new Claim("security-stamp", await users.GetSecurityStampAsync(user))], "Roamly.Applicant")));
                return Ok(new { state = review?.Status == "Rejected" ? "rejected" : "pending", note = review?.Reason, canMessage });
            }
            if (string.IsNullOrWhiteSpace(input.NewPassword)) return Ok(new { state = "changePassword" });
            if (input.NewPassword == input.Password)
                return BadRequest(new { message = "Choose a different password." });
            await using var transaction = await database.Database.BeginTransactionAsync(cancellationToken);
            user.MustChangePassword = false;
            var changed = await users.ChangePasswordAsync(user, input.Password, input.NewPassword);
            if (!changed.Succeeded)
                return BadRequest(new { message = string.Join(" ", changed.Errors.Select(error => error.Description)) });
            await transaction.CommitAsync(cancellationToken);
            passwordForSignIn = input.NewPassword;
        }
        // A partner that never had a plan stays outside the workspace: it can only reach the plan page until it pays.
        if (profile.RoleCode is "Supplier" or "Agency" &&
            !await database.PlanPurchases.AnyAsync(row => row.AccountId == profile.AccountId && row.Status == "Paid" &&
                row.ChargeKind == "Registration", cancellationToken) &&
            !await database.PartnerProfiles.AnyAsync(row => row.AccountId == profile.AccountId && row.ManualAccessUntilUtc != null, cancellationToken))
        {
            var checkedPassword = await signIn.CheckPasswordSignInAsync(user, passwordForSignIn, lockoutOnFailure: true);
            if (!checkedPassword.Succeeded) return Unauthorized();
            await signIn.SignOutAsync();
            await HttpContext.SignInAsync("Roamly.Applicant", new ClaimsPrincipal(new ClaimsIdentity(
                [new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
                 new Claim("security-stamp", await users.GetSecurityStampAsync(user)),
                 new Claim("roamly-purpose", "partner-subscription")], "Roamly.Applicant")));
            return Ok(new { state = "subscriptionRequired" });
        }
        var result = await signIn.PasswordSignInAsync(user, passwordForSignIn, input.Remember, lockoutOnFailure: true);
        if (!result.Succeeded) return Unauthorized();

        await HttpContext.SignOutAsync("Roamly.Applicant");
        var role = profile.RoleCode.ToLowerInvariant();
        return Ok(new
        {
            id = profile.AccountId, email = profile.Email, name = profile.DisplayName, role,
            supplierStatus = role == "supplier" ? "approved" : null,
            requiresSupplierSubscription = role == "supplier",
            agencyStatus = role == "agency" ? "approved" : null
        });
    }

    [HttpPost("logout")]
    [HttpPost("/account/sign-out")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        await signIn.SignOutAsync();
        await HttpContext.SignOutAsync("Roamly.Applicant");
        return Request.Path == "/account/sign-out" ? LocalRedirect("/travelerDashboard/sign-in.html") : NoContent();
    }
}
