using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Roamly.Web.Data;
using Roamly.Web.Data.Entities;

namespace Roamly.Web.Controllers;

[Authorize(Roles = "Traveler,Admin")]
[AutoValidateAntiforgeryToken]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
[Route("account/preferences")]
public sealed class AccountPreferencesController(RoamlyDbContext db, UserManager<RoamlyIdentityUser> users) : Controller
{
    [HttpGet("")]
    public async Task<IActionResult> Index(CancellationToken ct)
    {
        var account = await Traveler(ct);
        return account is null ? Forbid() : View(account);
    }

    [HttpPost("")]
    public async Task<IActionResult> Save(string? name, string? phone, string? homeLocation, string? language, string? currency,
        CancellationToken ct)
    {
        var account = await Traveler(ct);
        if (account is null) return Forbid();
        name = name?.Trim();
        phone = phone?.Trim();
        homeLocation = homeLocation?.Trim();
        if (!ModelState.IsValid || name is not { Length: >= 2 and <= 120 } ||
            phone?.Length > 32 || homeLocation?.Length > 120 || language is not ("ar" or "en") || currency is not ("JOD" or "USD"))
        {
            TempData["HostingError"] = "Check your name, contact details and preferences.";
            return RedirectToAction(nameof(Index));
        }

        account.DisplayName = name;
        account.Phone = phone;
        account.HomeLocation = homeLocation;
        account.PreferredLanguage = language;
        account.PreferredCurrency = currency;
        await db.SaveChangesAsync(ct);
        TempData["HostingNotice"] = "Account preferences saved.";
        return RedirectToAction(nameof(Index));
    }

    private async Task<Account?> Traveler(CancellationToken ct)
    {
        var user = await users.GetUserAsync(User);
        return user is null ? null : await db.Accounts.SingleOrDefaultAsync(row =>
            row.AccountId == user.AccountId && (row.RoleCode == "Traveler" || row.RoleCode == "Admin") && !row.IsSuspended, ct);
    }
}
