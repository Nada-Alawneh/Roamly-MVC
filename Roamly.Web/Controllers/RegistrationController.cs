using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using Roamly.Web.Data;
using Roamly.Web.Data.Entities;
using Roamly.Web.Services.Auth;
using Roamly.Web.Services.Hosting;
using Roamly.Web.Services.Media;

namespace Roamly.Web.Controllers;

// Every role starts the same way: create the account, then confirm the email with a code.
// AccountSessionController decides what comes next for each role.
[ApiController]
[Route("account/registration")]
public sealed class RegistrationController(
    RoamlyDbContext db, UserManager<RoamlyIdentityUser> users, RoleManager<IdentityRole<Guid>> roles,
    SignInManager<RoamlyIdentityUser> signIn, EmailCodeService codes, AccountMailSignal outbox, PhotoStore photos) : ControllerBase
{
    public sealed record Input(
        [Required, StringLength(120, MinimumLength = 2)] string Name,
        [Required, EmailAddress, StringLength(254)] string Email,
        [Required, StringLength(128, MinimumLength = 6)] string Password,
        [Required] string Role, bool Terms,
        [StringLength(160)] string? Company, [StringLength(100)] string? Registration,
        [StringLength(32)] string? Phone, string? Language, HostInput? Host);

    // Only a local host fills this part. It becomes the profile suppliers see after Roamly approves her.
    public sealed record HostInput(int PlaceId, [StringLength(120)] string? Town, List<string>? Dishes, [StringLength(500)] string? OtherDishes,
        List<string>? Days, int? Guests, [StringLength(HostDetails.MaxAbout)] string? About, IFormFile? Photo, List<IFormFile>? FoodPhotos);

    [HttpPost]
    [ValidateAntiForgeryToken]
    [EnableRateLimiting("registration")]
    [RequestSizeLimit(20_000_000)]
    public async Task<IActionResult> Register([FromForm] Input input, CancellationToken cancellationToken)
    {
        var role = input.Role switch { "traveler" => "Traveler", "agency" => "Agency", "supplier" => "Supplier", "host" => "Host", _ => null };
        if (!input.Terms || role is null || input.Name.Trim().Length < 2)
            return BadRequest(new { message = "Check your name, account type and agreement to the terms." });
        if (role is "Agency" or "Supplier" && (string.IsNullOrWhiteSpace(input.Company) || string.IsNullOrWhiteSpace(input.Registration)))
            return BadRequest(new { message = "Enter the business name and registration or license number." });
        var host = role == "Host" ? input.Host ?? new HostInput(0, null, null, null, null, null, null, null, null) : null;
        var details = host is null ? null : HostDetails.From(host.Dishes, host.OtherDishes, host.Days, host.Guests, host.About);
        if (host is not null && (string.IsNullOrWhiteSpace(input.Phone) || details is not { IsValid: true } ||
            !await db.Places.AnyAsync(row => row.PlaceId == host.PlaceId && row.IsActive, cancellationToken)))
            return BadRequest(new { message = "Check your phone number, your area and the dishes you cook." });

        var email = input.Email.Trim().ToLowerInvariant();
        if (await users.FindByEmailAsync(email) is { } existing)
        {
            // Someone who left before entering the code can register again with the same password and carry on.
            if (!existing.EmailConfirmed && (await signIn.CheckPasswordSignInAsync(existing, input.Password, lockoutOnFailure: true)).Succeeded &&
                await db.Accounts.SingleOrDefaultAsync(row => row.AccountId == existing.AccountId && !row.IsSuspended, cancellationToken) is { } waiting)
            {
                if (await codes.QueueAsync(waiting, cancellationToken))
                {
                    await db.SaveChangesAsync(cancellationToken);
                    outbox.Wake();
                }
                return Ok(new { state = "verifyEmail", email });
            }
            return Conflict(new { message = "An account with this email already exists. Sign in or reset your password." });
        }

        var account = new Account { AccountId = Guid.NewGuid(), Email = email, DisplayName = input.Name.Trim(), RoleCode = role, PreferredLanguage = input.Language == "ar" ? "ar" : "en",
            Phone = input.Phone?.Trim(), HomeLocation = host?.Town?.Trim() };
        var user = new RoamlyIdentityUser { AccountId = account.AccountId, Email = email, UserName = email, LockoutEnabled = true,
            // Partners choose a fresh password on their first sign-in after approval.
            MustChangePassword = role != "Traveler" };
        await using (var transaction = await db.Database.BeginTransactionAsync(cancellationToken))
        {
            db.Accounts.Add(account);
            await db.SaveChangesAsync(cancellationToken);
            var created = await users.CreateAsync(user, input.Password);
            if (!created.Succeeded)
                return BadRequest(new { message = created.Errors.Any(error => error.Code.StartsWith("Password", StringComparison.Ordinal))
                    ? "Use at least 6 characters with upper and lower case letters, a number and a symbol."
                    : string.Join(" ", created.Errors.Select(error => error.Description)) });
            if (!await roles.RoleExistsAsync(role) && !(await roles.CreateAsync(new IdentityRole<Guid>(role))).Succeeded)
                return StatusCode(503, new { message = "The role is temporarily unavailable. Try again." });
            if (!(await users.AddToRoleAsync(user, role)).Succeeded)
                return StatusCode(503, new { message = "The account could not be assigned. Try again." });
            if (role != "Traveler")
                db.AccountReviews.Add(new AccountReview { AccountId = account.AccountId, Status = "Pending",
                    ApplicationDetails = details is null ? null : string.Join(", ", details.Dishes) is var dishes && dishes.Length > 500 ? dishes[..500] : dishes });
            if (details is not null)
                db.LocalHostProfiles.Add(new LocalHostProfile { Id = account.AccountId, PlaceId = host!.PlaceId, TraditionalDishes = details.DishText, ProfileNotes = details.NoteText });
            if (role is "Agency" or "Supplier")
                db.PartnerProfiles.Add(new PartnerProfile
                {
                    AccountId = account.AccountId, BusinessName = input.Company!.Trim(), RegistrationNumber = input.Registration!.Trim(),
                    ContactPhone = input.Phone?.Trim(), ReviewStatus = "Pending", SubmittedUtc = DateTime.UtcNow
                });
            await codes.QueueAsync(account, cancellationToken);
            await db.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        }
        outbox.Wake();
        if (host is not null)
        {
            // Photos are extra: a photo that cannot be read never stops the application.
            await photos.AddFoodAsync(account.AccountId, host.FoodPhotos, cancellationToken);
            if (host.Photo is not null && await photos.SaveAvatarAsync(host.Photo, cancellationToken) is { } avatar)
            {
                account.AvatarStorageKey = avatar;
                await db.SaveChangesAsync(cancellationToken);
            }
        }
        return Ok(new { state = "verifyEmail", email });
    }
}
