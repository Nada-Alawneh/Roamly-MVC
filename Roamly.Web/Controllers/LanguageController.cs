using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Roamly.Web.Data;
using Roamly.Web.Data.Entities;

namespace Roamly.Web.Controllers;

/// <summary>Keeps the language a person reads the site in, so that their emails arrive in the same language.</summary>
[Authorize]
public sealed class LanguageController(RoamlyDbContext db, UserManager<RoamlyIdentityUser> users) : Controller
{
    // The header can only be sent by the site's own pages, which is enough protection for a language choice.
    [HttpPost("/account/language/{language:regex(^(ar|en)$)}")]
    [IgnoreAntiforgeryToken]
    public async Task<IActionResult> Save(string language, CancellationToken ct)
    {
        if (Request.Headers.XRequestedWith != "Roamly") return BadRequest();
        if (await users.GetUserAsync(User) is not { } user) return Forbid();
        await db.Accounts.Where(row => row.AccountId == user.AccountId && row.PreferredLanguage != language)
            .ExecuteUpdateAsync(set => set.SetProperty(row => row.PreferredLanguage, language), ct);
        return NoContent();
    }
}
