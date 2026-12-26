using System.Globalization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Roamly.Web.Data;
using Roamly.Web.Data.Entities;
using Roamly.Web.Services.Hosting;
using Roamly.Web.Services.Media;

namespace Roamly.Web.Controllers;

[Authorize(Roles = "Supplier,Host")]
[Route("hosting")]
[AutoValidateAntiforgeryToken]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class HostingController(HostingService hosting, UserManager<RoamlyIdentityUser> users, RoamlyDbContext db,
    PhotoStore photos) : Controller
{
    public sealed record Inbox(bool IsSupplier, IReadOnlyList<HostingService.RequestCard> Requests);
    public sealed record Thread(bool IsSupplier, HostingService.RequestCard Request, IReadOnlyList<ConversationAccess.ChatLine> Messages);
    public sealed record RequestInput(Guid HostId, string? Dish, string? StartsLocal, short PartySize, string? Fee,
        string? Notes, int PlaceId);
    public sealed record Directory(IReadOnlyList<HostingService.HostCard> Hosts, IReadOnlyList<HostingService.HostCard> All, int? Area, string? Dish);
    public sealed record ProfilePage(Account Account, LocalHostProfile? Profile, HostDetails Details, IReadOnlyList<HostingService.PlaceOption> Places, IReadOnlyList<HostingService.PlaceOption> Offered, IReadOnlyList<string> Photos);
    public sealed record ProfileInput(string? Name, string? Phone, string? Town, int PlaceId, List<string>? Dishes, string? OtherDishes,
        List<string>? Days, int? Guests, string? About, bool Accepting, List<int>? Places);

    [HttpGet("")]
    public async Task<IActionResult> Index(CancellationToken ct)
    {
        var actor = await FindActorAsync(ct);
        if (actor is null) return Forbid();
        var requests = await hosting.ListAsync(actor.AccountId, ct);
        var accepted = requests.Where(row => row.Status == "Accepted").Select(row => row.Id).ToArray();
        // Who signed each accepted request, so the list can name its next step.
        ViewData["Signers"] = (await db.AgreementSignatures.AsNoTracking().Where(row => row.AgreementKind == "hosting" && accepted.Contains(row.AgreementId))
            .Select(row => new { row.AgreementId, row.SignerId }).ToListAsync(ct)).ToLookup(row => row.AgreementId, row => row.SignerId);
        ViewData["Me"] = actor.AccountId;
        return View(new Inbox(actor.RoleCode == "Supplier", requests));
    }

    /// <summary>All the hosts a supplier can invite, with their dishes and photos.</summary>
    [HttpGet("hosts")]
    [Authorize(Roles = "Supplier")]
    public async Task<IActionResult> Hosts(int? area, string? dish, CancellationToken ct)
    {
        if (await FindActorAsync(ct) is null) return Forbid();
        var all = await hosting.HostsAsync(ct);
        return View(new Directory(all.Where(host => area is null || host.Areas.Any(place => place.Id == area))
            .Where(host => string.IsNullOrEmpty(dish) || host.Details.Dishes.Contains(dish, StringComparer.OrdinalIgnoreCase)).ToList(), all, area, dish));
    }

    [HttpGet("hosts/{id:guid}")]
    [Authorize(Roles = "Supplier")]
    public async Task<IActionResult> Host(Guid id, CancellationToken ct)
    {
        if (await FindActorAsync(ct) is null) return Forbid();
        return (await hosting.HostsAsync(ct, id)).SingleOrDefault() is { } host ? View(host) : NotFound();
    }

    [HttpGet("profile")]
    [Authorize(Roles = "Host")]
    public async Task<IActionResult> Profile(CancellationToken ct)
    {
        var actor = await FindActorAsync(ct);
        if (actor is null) return Forbid();
        var profile = await hosting.ProfileAsync(actor.AccountId, ct);
        var details = HostDetails.Read(profile?.TraditionalDishes, profile?.ProfileNotes);
        return View(new ProfilePage(actor, profile, details, await hosting.PlacesAsync(ct),
            await hosting.OfferedPlacesAsync(details.Places, ct), photos.FoodPhotos(actor.AccountId)));
    }

    [HttpPost("profile")]
    [Authorize(Roles = "Host")]
    public async Task<IActionResult> Profile(ProfileInput input, CancellationToken ct)
    {
        var actor = await FindActorAsync(ct);
        if (actor is null) return Forbid();
        var details = HostDetails.From(input.Dishes, input.OtherDishes, input.Days, input.Guests, input.About) with { Places = input.Places ?? [] };
        var (name, phone, town) = (input.Name?.Trim(), input.Phone?.Trim(), input.Town?.Trim());
        if (name is not { Length: >= 2 and <= 120 } || phone is not { Length: > 0 and <= 32 } || town?.Length > 120 || !details.IsValid ||
            !await hosting.SaveProfileAsync(actor.AccountId, input.PlaceId, details, input.Accepting, ct))
            TempData["HostingError"] = "Check your name, phone number, area and the dishes you cook.";
        else
        {
            await db.Accounts.Where(row => row.AccountId == actor.AccountId).ExecuteUpdateAsync(set => set
                .SetProperty(row => row.DisplayName, name).SetProperty(row => row.Phone, phone).SetProperty(row => row.HomeLocation, town), ct);
            TempData["HostingNotice"] = "Your profile is saved.";
        }
        return RedirectToAction(nameof(Profile));
    }

    [HttpPost("profile/photos")]
    [Authorize(Roles = "Host")]
    [RequestSizeLimit(35_000_000)]
    public async Task<IActionResult> AddPhotos(List<IFormFile>? foodPhotos, CancellationToken ct)
    {
        var actor = await FindActorAsync(ct);
        if (actor is null) return Forbid();
        if (await photos.AddFoodAsync(actor.AccountId, foodPhotos, ct) > 0) TempData["HostingNotice"] = "Photos saved.";
        else TempData["HostingError"] = "Choose a JPG, PNG or WebP photo under 5 MB, or an MP4 or WebM video under 20 MB.";
        return LocalRedirect("/hosting/profile#food-photos");
    }

    [HttpPost("profile/photos/remove")]
    [Authorize(Roles = "Host")]
    public async Task<IActionResult> RemovePhoto(string? name, CancellationToken ct)
    {
        var actor = await FindActorAsync(ct);
        if (actor is null) return Forbid();
        photos.DeleteFood(actor.AccountId, name);
        return LocalRedirect("/hosting/profile#food-photos");
    }

    [HttpPost("new")]
    [Authorize(Roles = "Supplier")]
    public async Task<IActionResult> Create(RequestInput input, CancellationToken ct)
    {
        var actor = await FindActorAsync(ct);
        if (actor is null) return Forbid();
        var dish = input.Dish?.Trim();
        var notes = input.Notes?.Trim();
        if (!ModelState.IsValid || dish is not { Length: > 0 and <= 160 } || notes?.Length > 500 ||
            input.PartySize is < 1 or > 100 ||
            !decimal.TryParse(input.Fee, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var fee) ||
            fee is <= 0 or > 100000 || fee * 1000 != decimal.Truncate(fee * 1000) ||
            !DateTime.TryParseExact(input.StartsLocal, "yyyy-MM-dd'T'HH:mm", CultureInfo.InvariantCulture, DateTimeStyles.None, out var local) ||
            HostingService.JordanTime.IsInvalidTime(local) || HostingService.JordanTime.IsAmbiguousTime(local) ||
            TimeZoneInfo.ConvertTimeToUtc(local, HostingService.JordanTime) <= DateTime.UtcNow)
        {
            TempData["HostingError"] = "Check the dish, future date, guest count and hosting fee.";
            return RedirectToAction(nameof(Host), new { id = input.HostId });
        }

        var id = await hosting.CreateAsync(actor.AccountId, input.HostId, dish,
            TimeZoneInfo.ConvertTimeToUtc(local, HostingService.JordanTime), input.PartySize, (long)(fee * 1000), notes, input.PlaceId, ct);
        if (id is not null)
        {
            TempData["HostingNotice"] = "Your request reached the host. Her answer will appear here.";
            return RedirectToAction(nameof(Details), new { id });
        }
        TempData["HostingError"] = "That host is no longer available for requests.";
        return RedirectToAction(nameof(Hosts));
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
        ViewData["Signers"] = await db.AgreementSignatures.Where(row => row.AgreementKind == "hosting" && row.AgreementId == id).Select(row => row.SignerId).ToListAsync(ct);
        ViewData["Me"] = actor.AccountId;
        if (!partial && thread.IsSupplier && request.Status == "Pending")
            ViewData["Areas"] = await hosting.AreasAsync(await db.HostingRequests.Where(row => row.Id == id).Select(row => row.HostId).SingleAsync(ct), ct);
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
            TempData["HostingError"] = "Choose a reason so the supplier understands.";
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
    public async Task<IActionResult> UpdateTerms(Guid id, string? startsLocal, short partySize, string? fee, int placeId, CancellationToken ct)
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
        var host = await db.HostingRequests.Where(row => row.Id == id && row.SupplierId == actor.AccountId).Select(row => row.HostId).SingleOrDefaultAsync(ct);
        if (!await hosting.CooksInAsync(host, placeId, ct))
        {
            TempData["HostingError"] = "Choose one of the host's areas.";
            return RedirectToAction(nameof(Details), new { id });
        }
        var changed = await db.HostingRequests.Where(row => row.Id == id && row.SupplierId == actor.AccountId && row.Status == "Pending")
            .ExecuteUpdateAsync(set => set.SetProperty(row => row.StartsUtc, utc)
                .SetProperty(row => row.PartySize, partySize).SetProperty(row => row.FeeMinor, minor).SetProperty(row => row.PlaceId, placeId), ct);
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
