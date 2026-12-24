using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Roamly.Web.Data;
using Roamly.Web.Data.Entities;
using Roamly.Web.Services.Auth;

namespace Roamly.Web.Controllers;

[ApiController]
[Route("account/registration")]
public sealed class RegistrationController(
    RoamlyDbContext db, UserManager<RoamlyIdentityUser> users, RoleManager<IdentityRole<Guid>> roles,
    SignInManager<RoamlyIdentityUser> signIn, AccountMailService mail) : ControllerBase
{
    public sealed record Input(
        [Required, StringLength(120, MinimumLength = 2)] string Name,
        [Required, EmailAddress, StringLength(254)] string Email,
        [Required, StringLength(128, MinimumLength = 6)] string Password,
        [Required] string Role, bool Terms,
        [StringLength(160)] string? Company, [StringLength(100)] string? Registration,
        [StringLength(500)] string? Dishes, string? Language = null);

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Register(Input input, CancellationToken cancellationToken)
    {
        var role = input.Role switch { "traveler" => "Traveler", "agency" => "Agency", "supplier" => "Supplier", "host" => "Host", _ => null };
        if (!input.Terms || role is null || input.Name.Trim().Length < 2)
            return BadRequest(new { message = "Check your name, account type and agreement to the terms." });
        if (role is "Agency" or "Supplier" && (string.IsNullOrWhiteSpace(input.Company) || string.IsNullOrWhiteSpace(input.Registration)))
            return BadRequest(new { message = "Enter the business name and registration or license number." });

        var email = input.Email.Trim().ToLowerInvariant();
        if (await users.FindByEmailAsync(email) is not null)
            return Conflict(new { message = "An account with this email already exists." });

        var account = new Account { AccountId = Guid.NewGuid(), Email = email, DisplayName = input.Name.Trim(), RoleCode = role, PreferredLanguage = input.Language == "ar" ? "ar" : "en" };
        var partner = role != "Traveler";
        var user = new RoamlyIdentityUser
        {
            AccountId = account.AccountId, Email = email, UserName = email, LockoutEnabled = true,
            MustChangePassword = partner
        };
        await using (var transaction = await db.Database.BeginTransactionAsync(cancellationToken))
        {
            db.Accounts.Add(account);
            await db.SaveChangesAsync(cancellationToken);
            var created = await users.CreateAsync(user, input.Password);
            if (!created.Succeeded)
                return BadRequest(new { message = string.Join(" ", created.Errors.Select(error => error.Description)) });
            if (!await roles.RoleExistsAsync(role) && !(await roles.CreateAsync(new IdentityRole<Guid>(role))).Succeeded)
                return StatusCode(503, new { message = "The role is temporarily unavailable. Try again." });
            if (!(await users.AddToRoleAsync(user, role)).Succeeded)
                return StatusCode(503, new { message = "The account could not be assigned. Try again." });
            if (partner)
                db.AccountReviews.Add(new AccountReview { AccountId = account.AccountId, Status = "Pending", ApplicationDetails = input.Dishes?.Trim() });
            if (role is "Agency" or "Supplier")
                db.PartnerProfiles.Add(new PartnerProfile
                {
                    AccountId = account.AccountId, BusinessName = input.Company!.Trim(), RegistrationNumber = input.Registration!.Trim(),
                    ReviewStatus = "Pending", SubmittedUtc = DateTime.UtcNow
                });
            mail.Queue(account, "registration:received", partner ? "Roamly application received" : "Welcome to Roamly",
                partner ? "Your application is under review. Sign in with the password you chose to check its status."
                    : "Your traveler account is ready.");
            mail.Queue(account, "email-verify:registration", "Verify your Roamly email",
                "Confirm that this email address belongs to you.");
            await db.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        }

        if (partner) return Ok(new { pending = true, verifyUrl = $"/account/email/verify?userId={user.Id}&pending=true" });

        await signIn.SignInAsync(user, isPersistent: false);
        return Ok(new { id = account.AccountId, account.Email, name = account.DisplayName, role = input.Role });
    }
}
