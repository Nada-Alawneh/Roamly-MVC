using System.Globalization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Roamly.Web.Data;
using Roamly.Web.Data.Entities;
using Roamly.Web.Services.Hosting;

namespace Roamly.Web.Controllers;

[Authorize(Roles = "Supplier,Host")]
[Route("hosting")]
[AutoValidateAntiforgeryToken]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class HostingController(HostingService hosting, UserManager<RoamlyIdentityUser> users, RoamlyDbContext db) : Controller
{
    public sealed record Inbox(bool IsSupplier, string Name, IReadOnlyList<HostingService.HostOption> Hosts,
        IReadOnlyList<HostingService.RequestCard> Requests, LocalHostProfile? Profile, IReadOnlyList<HostingService.PlaceOption> Places);
    public sealed record Thread(bool IsSupplier, HostingService.RequestCard Request, IReadOnlyList<ConversationAccess.ChatLine> Messages);
    public sealed record RequestInput(Guid HostId, string? Dish, string? StartsLocal, short PartySize, string? Fee,
        string? Notes, string? PrivateMeetingDetails);

    [HttpGet("")]
    public async Task<IActionResult> Index(int? area, string? dish, CancellationToken ct)
    {
        var actor = await FindActorAsync(ct);
        if (actor is null) return Forbid();
        var supplier = actor.RoleCode == "Supplier";
        var searchDish = dish?.Trim();
        var hosts = supplier ? await hosting.AvailableHostsAsync(ct) : [];
        ViewData["HostArea"] = area;
        ViewData["HostDish"] = searchDish;
        return View(new Inbox(supplier, actor.DisplayName, hosts
                .Where(host => area is null || host.PlaceId == area)
                .Where(host => string.IsNullOrWhiteSpace(searchDish) || host.Dishes?.Contains(searchDish, StringComparison.OrdinalIgnoreCase) == true)
                .ToList(),
            await hosting.ListAsync(actor.AccountId, ct), supplier ? null : await hosting.ProfileAsync(actor.AccountId, ct),
            await hosting.PlacesAsync(ct)));
    }

    [HttpPost("profile")]
    [Authorize(Roles = "Host")]
    public async Task<IActionResult> Profile(int placeId, string? dishes, string? availability, bool accepting, CancellationToken ct)
    {
        var actor = await FindActorAsync(ct);
        if (actor is null) return Forbid();
        if (dishes?.Length > 1000 || availability?.Length > 1000 ||
            !await hosting.SaveProfileAsync(actor.AccountId, placeId, dishes?.Trim(), availability?.Trim(), accepting, ct))
            TempData["HostingError"] = "Choose an area in Jordan and check the length of your profile details.";
        else
            TempData["HostingNotice"] = "Your hosting profile was saved.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost("new")]
    [Authorize(Roles = "Supplier")]
    public async Task<IActionResult> Create(RequestInput input, CancellationToken ct)
    {
        var actor = await FindActorAsync(ct);
        if (actor is null) return Forbid();
        var dish = input.Dish?.Trim();
        var notes = input.Notes?.Trim();
        var meeting = input.PrivateMeetingDetails?.Trim();
        if (!ModelState.IsValid || dish is not { Length: > 0 and <= 160 } || notes?.Length > 500 || meeting?.Length > 500 ||
            input.PartySize is < 1 or > 100 ||
            !decimal.TryParse(input.Fee, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var fee) ||
            fee is <= 0 or > 100000 || fee * 1000 != decimal.Truncate(fee * 1000) ||
            !DateTime.TryParseExact(input.StartsLocal, "yyyy-MM-dd'T'HH:mm", CultureInfo.InvariantCulture, DateTimeStyles.None, out var local) ||
            HostingService.JordanTime.IsInvalidTime(local) || HostingService.JordanTime.IsAmbiguousTime(local) ||
            TimeZoneInfo.ConvertTimeToUtc(local, HostingService.JordanTime) <= DateTime.UtcNow)
        {
            TempData["HostingError"] = "Check the dish, future date, guest count and hosting fee.";
            return RedirectToAction(nameof(Index));
        }

        var id = await hosting.CreateAsync(actor.AccountId, input.HostId, dish,
            TimeZoneInfo.ConvertTimeToUtc(local, HostingService.JordanTime), input.PartySize, (long)(fee * 1000), notes, meeting, ct);
        if (id is not null) return RedirectToAction(nameof(Details), new { id });
        TempData["HostingError"] = "That host is no longer available for requests.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet("{id:guid}")]
    public Task<IActionResult> Details(Guid id, CancellationToken ct) => OpenThreadAsync(id, false, ct);

    [HttpGet("{id:guid}/updates")]
    public Task<IActionResult> Updates(Guid id, CancellationToken ct) => OpenThreadAsync(id, true, ct);

    private async Task<IActionResult> OpenThreadAsync(Guid id, bool partial, CancellationToken ct)
    {
        var actor = await FindActorAsync(ct);
        if (actor is null) return Forbid();
        var request = await hosting.FindAsync(actor.AccountId, id, ct);
        if (request is null) return NotFound();
        var thread = new Thread(actor.RoleCode == "Supplier", request, await hosting.ReadChatAsync(actor.AccountId, actor.RoleCode, id, ct));
        return partial ? PartialView("_ThreadUpdates", thread) : View("Details", thread);
    }

    [HttpPost("{id:guid}/messages")]
    public async Task<IActionResult> Message(Guid id, string? body, CancellationToken ct)
    {
        var actor = await FindActorAsync(ct);
        if (actor is null) return Forbid();
        body = body?.Trim();
        if (body is not { Length: > 0 and <= 2000 })
            TempData["HostingError"] = "Enter a message of up to 2,000 characters.";
        else if (!await hosting.SendMessageAsync(actor.AccountId, actor.RoleCode, id, body, ct)) return NotFound();
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost("{id:guid}/decision")]
    [Authorize(Roles = "Host")]
    public async Task<IActionResult> Decide(Guid id, string? decision, string? reason, string? termsVersion, CancellationToken ct)
    {
        var actor = await FindActorAsync(ct);
        if (actor is null) return Forbid();
        reason = reason?.Trim();
        if (decision is not ("Accepted" or "Rejected") || reason?.Length > 500 ||
            (decision == "Rejected" && string.IsNullOrWhiteSpace(reason)))
            TempData["HostingError"] = "Add a reason before declining a request.";
        else
        {
            var version = new byte[8];
            if (!Convert.TryFromBase64String(termsVersion ?? "", version, out var written) || written != version.Length ||
                !await hosting.DecideAsync(actor.AccountId, id, decision, decision == "Rejected" ? reason : null, version, ct))
                TempData["HostingError"] = "The request changed or was already decided. Review the current terms.";
        }
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost("{id:guid}/terms")]
    [Authorize(Roles = "Supplier")]
    public async Task<IActionResult> UpdateTerms(Guid id, string? startsLocal, short partySize, string? fee, CancellationToken ct)
    {
        var actor = await FindActorAsync(ct);
        if (actor is null) return Forbid();
        if (partySize is < 1 or > 100 || !decimal.TryParse(fee, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var amount) ||
            amount is <= 0 or > 100000 || amount * 1000 != decimal.Truncate(amount * 1000) ||
            !DateTime.TryParseExact(startsLocal, "yyyy-MM-dd'T'HH:mm", CultureInfo.InvariantCulture, DateTimeStyles.None, out var local) ||
            HostingService.JordanTime.IsInvalidTime(local) || HostingService.JordanTime.IsAmbiguousTime(local) ||
            TimeZoneInfo.ConvertTimeToUtc(local, HostingService.JordanTime) <= DateTime.UtcNow)
        {
            TempData["HostingError"] = "Check the date, guest count and hosting fee.";
            return RedirectToAction(nameof(Details), new { id });
        }
        var utc = TimeZoneInfo.ConvertTimeToUtc(local, HostingService.JordanTime);
        var minor = (long)(amount * 1000);
        var changed = await db.HostingRequests.Where(row => row.Id == id && row.SupplierId == actor.AccountId && row.Status == "Pending")
            .ExecuteUpdateAsync(set => set.SetProperty(row => row.StartsUtc, utc)
                .SetProperty(row => row.PartySize, partySize).SetProperty(row => row.FeeMinor, minor), ct);
        if (changed == 0) TempData["HostingError"] = "Only pending hosting requests can be edited.";
        else TempData["HostingNotice"] = "Updated hosting terms are ready for review.";
        return RedirectToAction(nameof(Details), new { id });
    }

    private async Task<Account?> FindActorAsync(CancellationToken ct)
    {
        var user = await users.GetUserAsync(User);
        return user is null ? null : await db.Accounts.AsNoTracking().SingleOrDefaultAsync(account =>
            account.AccountId == user.AccountId && !account.IsSuspended &&
            ((account.RoleCode == "Supplier" && User.IsInRole("Supplier")) ||
             (account.RoleCode == "Host" && User.IsInRole("Host"))), ct);
    }
}
