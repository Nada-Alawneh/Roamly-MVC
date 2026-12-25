using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Roamly.Web.Data;
using Roamly.Web.Data.Entities;
using Roamly.Web.Services.Dashboards;

namespace Roamly.Web.Controllers;

/// <summary>The first page of every working account: numbers, charts and what needs an action.</summary>
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class DashboardController(RoamlyDbContext db, UserManager<RoamlyIdentityUser> users, DashboardService dashboards,
    Roamly.Web.Services.Display.ExchangeRates rates) : Controller
{
    [Authorize(Roles = "Supplier")]
    [HttpGet("/supplier/overview")]
    public Task<IActionResult> Supplier(string? range, CancellationToken ct) => Page("Supplier", account => dashboards.SupplierAsync(account, range, ct), ct);

    [Authorize(Roles = "Agency")]
    [HttpGet("/agency")]
    public Task<IActionResult> Agency(string? range, CancellationToken ct) => Page("Agency", account => dashboards.AgencyAsync(account, range, ct), ct);

    [Authorize(Roles = "Host")]
    [HttpGet("/hosting/overview")]
    public Task<IActionResult> Host(string? range, CancellationToken ct) => Page("Host", account => dashboards.HostAsync(account, range, ct), ct);

    [Authorize(Roles = "Admin")]
    [HttpGet("/admin/overview")]
    public Task<IActionResult> Admin(string? range, CancellationToken ct) => Page("Admin", account => dashboards.AdminAsync(account, range, ct), ct);

    private async Task<IActionResult> Page(string role, Func<Account, Task<DashboardBoard>> load, CancellationToken ct)
    {
        var identity = await users.GetUserAsync(User);
        var account = identity is null ? null : await db.Accounts.AsNoTracking()
            .SingleOrDefaultAsync(row => row.AccountId == identity.AccountId && row.RoleCode == role && !row.IsSuspended &&
                (role == "Admin" || db.AccountReviews.Where(review => review.AccountId == row.AccountId)
                    .OrderByDescending(review => review.CreatedUtc).Select(review => review.Status).FirstOrDefault() == "Approved"), ct);
        return account is null ? Forbid() : View("Index", (await load(account)).In(await rates.ForAsync(HttpContext)));
    }
}
