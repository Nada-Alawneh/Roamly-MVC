using System.Text.Json;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Roamly.Web.Data;
using Roamly.Web.Data.Entities;

namespace Roamly.Web.Services.Auth;

public static class AccountProvisioner
{
    private sealed record ImportAccount(string Name, string Email, string Role, string Password);

    public static async Task ImportAsync(IServiceProvider services, TextReader input)
    {
        var entries = JsonSerializer.Deserialize<ImportAccount[]>(await input.ReadToEndAsync(),
            new JsonSerializerOptions(JsonSerializerDefaults.Web)) ?? [];
        var expected = new[] { "Admin", "Agency", "Host", "Supplier", "Traveler" };
        if (!entries.Select(entry => entry.Role).Order().SequenceEqual(expected) ||
            entries.Any(entry => string.IsNullOrWhiteSpace(entry.Name) || string.IsNullOrWhiteSpace(entry.Email) ||
                                 string.IsNullOrEmpty(entry.Password)) ||
            entries.Select(entry => entry.Email).Distinct(StringComparer.OrdinalIgnoreCase).Count() != expected.Length)
            throw new InvalidOperationException("Supply five distinct accounts, one for each supported role.");

        await using var scope = services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<RoamlyDbContext>();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<RoamlyIdentityUser>>();
        var roles = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole<Guid>>>();
        await using var transaction = await db.Database.BeginTransactionAsync();
        var actorId = Guid.Empty;
        foreach (var entry in entries.OrderBy(entry => entry.Role == "Admin" ? 0 : 1))
        {
            if (!await roles.RoleExistsAsync(entry.Role))
                Check(await roles.CreateAsync(new IdentityRole<Guid>(entry.Role)), entry.Role);

            var email = entry.Email.Trim().ToLowerInvariant();
            var profile = await db.Accounts.SingleOrDefaultAsync(account => account.NormalizedEmail == email.ToUpperInvariant());
            var user = await users.FindByEmailAsync(email);
            if (profile is null && user is null)
            {
                profile = new Account { AccountId = Guid.NewGuid(), DisplayName = entry.Name, Email = email, RoleCode = entry.Role };
                db.Accounts.Add(profile);
                await db.SaveChangesAsync();
                user = new RoamlyIdentityUser
                {
                    AccountId = profile.AccountId, UserName = email, Email = email,
                    EmailConfirmed = true, LockoutEnabled = true
                };
                Check(await users.CreateAsync(user, entry.Password), entry.Role);
                Check(await users.AddToRoleAsync(user, entry.Role), entry.Role);
            }
            if (profile is null || user is null || profile.IsSuspended ||
                user.AccountId != profile.AccountId || profile.RoleCode != entry.Role ||
                !user.EmailConfirmed || !await users.IsInRoleAsync(user, entry.Role) ||
                !await users.CheckPasswordAsync(user, entry.Password))
                throw new InvalidOperationException($"The {entry.Role} account conflicts with an existing account.");

            if (entry.Role == "Admin") actorId = profile.AccountId;
            if ((entry.Role is "Agency" or "Supplier" or "Host") &&
                !await db.AccountReviews.AnyAsync(review => review.AccountId == profile.AccountId))
            {
                db.AccountReviews.Add(new AccountReview
                {
                    AccountId = profile.AccountId, ReviewerId = actorId, Status = "Approved",
                    DecidedUtc = DateTime.UtcNow, Reason = "Owner-provisioned account."
                });
                await db.SaveChangesAsync();
            }
        }

        await transaction.CommitAsync();
        Console.WriteLine("Verified and provisioned all five Identity accounts.");
    }

    private static void Check(IdentityResult result, string role)
    {
        if (!result.Succeeded)
            throw new InvalidOperationException($"{role} provisioning failed: {string.Join(", ", result.Errors.Select(error => error.Code))}");
    }
}
