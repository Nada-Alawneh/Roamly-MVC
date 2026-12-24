using System.Text.Json;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Roamly.Web.Data;
using Roamly.Web.Data.Entities;

namespace Roamly.Web.Services.Auth;

// One emailed code proves ownership of an address. It confirms a new account and also signs in without a password.
// Only the hash of the latest code is kept. The code works once, for ten minutes and five attempts.
public sealed class EmailCodeService(UserManager<RoamlyIdentityUser> users, IPasswordHasher<RoamlyIdentityUser> hasher,
    RoamlyDbContext db, AccountMailService mail)
{
    public enum Result { Accepted, Wrong, Expired }

    public const string EventPrefix = "email-code:";
    public static readonly TimeSpan Lifetime = TimeSpan.FromMinutes(10);
    public static readonly TimeSpan ResendDelay = TimeSpan.FromSeconds(60);
    private const int Attempts = 5;
    private const int CodesPerHour = 6;
    private const string Provider = "Roamly";
    private const string TokenName = "EmailCode";
    private sealed record Stored(string Hash, DateTime ExpiresUtc, int AttemptsLeft);

    // Returns false when a code was requested a moment ago or too many were requested this hour.
    public async Task<bool> QueueAsync(Account account, CancellationToken ct)
    {
        var hourAgo = DateTime.UtcNow.AddHours(-1);
        var recent = await db.Notifications.AsNoTracking()
            .Where(row => row.AccountId == account.AccountId && row.EventKey.StartsWith(EventPrefix) && row.CreatedUtc > hourAgo)
            .Select(row => row.CreatedUtc).ToListAsync(ct);
        if (recent.Count >= CodesPerHour || recent.Any(sent => sent > DateTime.UtcNow - ResendDelay)) return false;
        mail.QueueCode(account);
        return true;
    }

    // Called when the email is about to leave, so the ten minutes start with delivery and no code waits in the queue.
    public async Task<string> IssueAsync(RoamlyIdentityUser user)
    {
        var code = System.Security.Cryptography.RandomNumberGenerator.GetInt32(1_000_000).ToString("D6");
        var stored = new Stored(hasher.HashPassword(user, code), DateTime.UtcNow + Lifetime, Attempts);
        if (!(await users.SetAuthenticationTokenAsync(user, Provider, TokenName, JsonSerializer.Serialize(stored))).Succeeded)
            throw new InvalidOperationException("The email code could not be saved.");
        return code;
    }

    public async Task<Result> RedeemAsync(RoamlyIdentityUser user, string code)
    {
        var json = await users.GetAuthenticationTokenAsync(user, Provider, TokenName);
        var stored = json is null ? null : JsonSerializer.Deserialize<Stored>(json);
        if (stored is null || stored.AttemptsLeft <= 0 || stored.ExpiresUtc <= DateTime.UtcNow) return Result.Expired;

        // Spend the attempt before comparing. A parallel request loses the concurrency check and is refused.
        var spent = stored with { AttemptsLeft = stored.AttemptsLeft - 1 };
        if (!(await users.SetAuthenticationTokenAsync(user, Provider, TokenName, JsonSerializer.Serialize(spent))).Succeeded)
            return Result.Wrong;
        if (hasher.VerifyHashedPassword(user, stored.Hash, code) == PasswordVerificationResult.Failed)
            return spent.AttemptsLeft == 0 ? Result.Expired : Result.Wrong;
        return (await users.RemoveAuthenticationTokenAsync(user, Provider, TokenName)).Succeeded ? Result.Accepted : Result.Wrong;
    }
}
