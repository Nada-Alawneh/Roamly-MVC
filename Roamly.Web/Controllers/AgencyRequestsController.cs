using System.Data;
using System.Globalization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Roamly.Web.Data;
using Roamly.Web.Data.Entities;
using Roamly.Web.Services.Agreements;
using Roamly.Web.Services.Catalog;
using Roamly.Web.Services.AI;

namespace Roamly.Web.Controllers;

/// <summary>A travel agency browses suppliers, asks them for what it needs and adds the agreed price to a package.</summary>
[AutoValidateAntiforgeryToken]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
[Route("agency")]
public sealed class AgencyRequestsController(RoamlyDbContext db, UserManager<RoamlyIdentityUser> users,
    SupplierCatalogService catalog, ServiceOfferTranslator translator) : Controller
{
    public sealed record SupplierCard(Guid Id, string Name, string? Avatar, List<SupplierCatalogService.CatalogItem> Services);
    public sealed record Directory(List<SupplierCard> Suppliers, List<(int Id, string English, string Arabic)> Areas,
        List<Category> Categories, int? Area, byte? Category, bool Any);
    public sealed record SupplierPage(SupplierCard Supplier, List<Place> Places);
    public sealed record Choice(Guid PackageId, string Title, string? TitleArabic, short Day);
    public sealed record Record(SupplierInquiries.Row Row, bool IsAgency, List<Choice> Packages, string? PackageTitle, string? PackageTitleArabic);
    public sealed record Input(Guid? ServiceId, string? Activity, int PlaceId, DateOnly Date, TimeOnly Time, short Guests, bool PerPerson, string? Details);

    private IQueryable<PartnerProfile> Suppliers => db.PartnerProfiles.AsNoTracking().Where(profile =>
        profile.ReviewStatus == "Approved" && profile.Account.RoleCode == "Supplier" && !profile.Account.IsSuspended);

    // What each supplier shows an agency: the published services. A dish agreed with a host is sold by the supplier alone.
    private async Task<List<SupplierCard>> Cards(IQueryable<PartnerProfile> suppliers, CancellationToken ct)
    {
        var people = await suppliers.OrderBy(row => row.BusinessName)
            .Select(row => new { row.AccountId, row.BusinessName, row.Account.AvatarStorageKey }).ToListAsync(ct);
        var ids = people.Select(row => row.AccountId).ToArray();
        var owners = await db.SupplierServices.Where(row => ids.Contains(row.SupplierId) &&
                !db.HostingRequests.Any(host => host.ServiceId == row.ServiceId && host.Status == "Accepted"))
            .ToDictionaryAsync(row => row.ServiceId, row => row.SupplierId, ct);
        var services = (await catalog.PublicAsync(ct)).Where(item => owners.ContainsKey(item.Id)).ToLookup(item => owners[item.Id]);
        return people.Select(row => new SupplierCard(row.AccountId, row.BusinessName, row.AvatarStorageKey, services[row.AccountId].ToList())).ToList();
    }

    [Authorize(Roles = "Agency")]
    [HttpGet("suppliers")]
    public async Task<IActionResult> Index(int? area, byte? category, CancellationToken ct)
    {
        if (await Actor("Agency", ct) is null) return Forbid();
        var all = await Cards(Suppliers, ct);
        var services = all.SelectMany(card => card.Services).ToList();
        var places = services.Select(item => item.PlaceId).Distinct().ToArray();
        var areas = (await db.Places.Where(row => places.Contains(row.PlaceId)).OrderBy(row => row.EnglishName).ToListAsync(ct))
            .Select(row => (row.PlaceId, row.EnglishName, row.ArabicName)).ToList();
        var branches = await db.ServiceBranches.ToDictionaryAsync(row => row.BranchId, row => row.CategoryId, ct);
        var shown = all.Where(card => (area is null && category is null) || card.Services.Any(item =>
            (area is null || item.PlaceId == area) && (category is null || branches.GetValueOrDefault(item.BranchId) == category)))
            .OrderByDescending(card => card.Services.Count).ToList();
        return View(new Directory(shown, areas, await db.Categories.OrderBy(row => row.CategoryId).ToListAsync(ct), area, category, all.Count > 0));
    }

    [Authorize(Roles = "Agency")]
    [HttpGet("suppliers/{id:guid}")]
    public async Task<IActionResult> Supplier(Guid id, CancellationToken ct)
    {
        if (await Actor("Agency", ct) is null) return Forbid();
        var card = (await Cards(Suppliers.Where(row => row.AccountId == id), ct)).SingleOrDefault();
        return card is null ? NotFound() : View(new SupplierPage(card, await NarrativePlaceOptions.Load(db, ct, card.Services.Select(item => item.PlaceId).ToArray())));
    }

    [Authorize(Roles = "Agency")]
    [HttpPost("suppliers/{id:guid}")]
    public async Task<IActionResult> Ask(Guid id, Input input, CancellationToken ct)
    {
        if (await Actor("Agency", ct) is not { } actor) return Forbid();
        var card = (await Cards(Suppliers.Where(row => row.AccountId == id), ct)).SingleOrDefault();
        if (card is null) return NotFound();
        var service = card.Services.FirstOrDefault(item => item.Id == input.ServiceId);
        var activity = input.Activity?.Trim() is { Length: > 0 } typed ? typed : service?.Title;
        var place = input.PlaceId > 0 ? input.PlaceId : service?.PlaceId ?? 0;
        if (!ModelState.IsValid || activity is not { Length: <= 160 } || input.Details?.Length > 1500 || input.Guests is < 1 or > 100 ||
            input.Date <= BookingDesk.Today || !await db.Places.AnyAsync(row => row.PlaceId == place, ct))
        {
            TempData["HostingError"] = "Write what you need, and choose the destination, a date from tomorrow and the group.";
            return RedirectToAction(nameof(Supplier), new { id });
        }
        // A listed service already has both names; only the agency's own words need the other language.
        var (english, arabic) = (activity, service?.TitleArabic);
        if (service is null || activity != service.Title)
        {
            var (texts, _) = await translator.BothAsync(ct, new ServiceOfferTranslator.Field("activity", activity, 160));
            (english, arabic) = (texts["activity"].English ?? activity, texts["activity"].Arabic);
        }
        var request = new SupplierInquiry
        {
            Id = Guid.NewGuid(), AgencyId = actor.AccountId, SupplierId = id, ServiceId = service?.Id, PlaceId = place,
            Activity = english, ActivityArabic = arabic, Details = input.Details?.Trim(),
            LocalTime = input.Date.ToDateTime(input.Time), GroupSize = input.Guests, PerPerson = input.PerPerson, Status = "Pending"
        };
        db.SupplierInquiries.Add(request);
        SupplierInquiries.Notify(db, id, request.Id, "Pending", "A travel agency asks if you can provide a service.");
        await db.SaveChangesAsync(ct);
        TempData["HostingNotice"] = "Your request is sent.";
        return RedirectToAction(nameof(Details), new { id = request.Id });
    }

    [Authorize(Roles = "Agency")]
    [HttpGet("requests")]
    public async Task<IActionResult> Requests(CancellationToken ct)
    {
        if (await Actor("Agency", ct) is not { } actor) return Forbid();
        return View(await SupplierInquiries.ListAsync(db, db.SupplierInquiries.Where(row => row.AgencyId == actor.AccountId), ct));
    }

    [Authorize(Roles = "Agency,Supplier")]
    [HttpGet("requests/{id:guid}")]
    public async Task<IActionResult> Details(Guid id, CancellationToken ct)
    {
        if (await Actor(User.IsInRole("Agency") ? "Agency" : "Supplier", ct) is not { } actor) return Forbid();
        var row = (await SupplierInquiries.ListAsync(db, db.SupplierInquiries.Where(row => row.Id == id &&
            (row.AgencyId == actor.AccountId || row.SupplierId == actor.AccountId)), ct)).SingleOrDefault();
        if (row is null) return NotFound();
        var agency = row.Request.AgencyId == actor.AccountId;
        var package = row.Status == "Added" ? await db.CoordinationRequests.Where(item => item.RequestId == row.Request.RequestId)
            .Select(item => new { item.AgencyPackage.Title, item.AgencyPackage.TitleArabic }).SingleOrDefaultAsync(ct) : null;
        return View(new Record(row, agency, agency && row.Status == "Quoted" && !row.Lapsed ? await Matching(row.Request, ct) : [],
            package?.Title, package?.TitleArabic));
    }

    // Drafts whose program is in that destination on that day, for a group the price fits.
    private async Task<List<Choice>> Matching(SupplierInquiry request, CancellationToken ct)
    {
        var date = DateOnly.FromDateTime(request.LocalTime);
        var drafts = await db.AgencyPackages.AsNoTracking().Include(row => row.PackageDays)
            .Where(row => row.AgencyId == request.AgencyId && row.Status == "Draft" && row.StartDate <= date && row.EndDate >= date &&
                (request.PerPerson ? row.Capacity <= request.GroupSize : row.Capacity == request.GroupSize)).ToListAsync(ct);
        return drafts.Select(row => new { row, Day = (short)(date.DayNumber - row.StartDate!.Value.DayNumber + 1) })
            .Where(item => item.row.PackageDays.Any(day => day.DayNumber == item.Day && day.DestinationId == request.PlaceId))
            .Select(item => new Choice(item.row.PackageId, item.row.Title, item.row.TitleArabic, item.Day)).ToList();
    }

    [Authorize(Roles = "Supplier")]
    [HttpPost("requests/{id:guid}/answer")]
    public async Task<IActionResult> Answer(Guid id, string? price, string? note, string? decision, CancellationToken ct)
    {
        if (await Actor("Supplier", ct) is not { } actor) return Forbid();
        var request = await db.SupplierInquiries.SingleOrDefaultAsync(row => row.Id == id && row.SupplierId == actor.AccountId &&
            (row.Status == "Pending" || row.Status == "Quoted"), ct);
        if (request is null) return NotFound();
        note = note?.Trim();
        if (decision == "Declined" && note is { Length: > 0 and <= 500 })
        {
            (request.Status, request.Answer) = ("Declined", note);
            SupplierInquiries.Notify(db, request.AgencyId, id, "Declined", "The supplier cannot provide what you asked for.");
        }
        else if (decision == "Quoted" && decimal.TryParse(price, NumberStyles.Number, CultureInfo.InvariantCulture, out var amount) &&
            amount is > 0 and <= 100000 && note is not { Length: > 500 })
        {
            (request.Status, request.Answer) = ("Quoted", note);
            request.QuotedMinor = (long)(amount * 1000);
            request.QuoteExpiresUtc = DateTime.UtcNow.AddDays(7);
            SupplierInquiries.Notify(db, request.AgencyId, id, "Quoted", "The supplier sent a price for your request.");
        }
        else
        {
            TempData["HostingError"] = "The response could not be saved. Check the price or reason.";
            return RedirectToAction(nameof(Details), new { id });
        }
        await db.SaveChangesAsync(ct);
        TempData["HostingNotice"] = "Your answer is sent.";
        return RedirectToAction(nameof(Details), new { id });
    }

    [Authorize(Roles = "Agency")]
    [HttpPost("requests/{id:guid}/cancel")]
    public async Task<IActionResult> Cancel(Guid id, CancellationToken ct)
    {
        if (await Actor("Agency", ct) is not { } actor) return Forbid();
        var request = await db.SupplierInquiries.SingleOrDefaultAsync(row => row.Id == id && row.AgencyId == actor.AccountId &&
            (row.Status == "Pending" || row.Status == "Quoted"), ct);
        if (request is null) return NotFound();
        request.Status = "Cancelled";
        SupplierInquiries.Notify(db, request.SupplierId, id, "Cancelled", "A travel agency cancelled its request.");
        await db.SaveChangesAsync(ct);
        TempData["HostingNotice"] = "The request is cancelled.";
        return RedirectToAction(nameof(Details), new { id });
    }

    // Adding is agreeing to the price: it becomes an ordinary package activity that both sides sign.
    [Authorize(Roles = "Agency")]
    [HttpPost("requests/{id:guid}/add")]
    public async Task<IActionResult> Add(Guid id, Guid packageId, CancellationToken ct)
    {
        if (await Actor("Agency", ct) is not { } actor) return Forbid();
        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        var row = (await SupplierInquiries.ListAsync(db, db.SupplierInquiries.Where(item => item.Id == id && item.AgencyId == actor.AccountId), ct)).SingleOrDefault();
        if (row is null) return NotFound();
        var request = await db.SupplierInquiries.SingleAsync(item => item.Id == id, ct);
        var choice = row.Status == "Quoted" && !row.Lapsed ? (await Matching(request, ct)).FirstOrDefault(item => item.PackageId == packageId) : null;
        if (choice is null)
        {
            TempData["HostingError"] = "This package does not match the request, or the price expired.";
            return RedirectToAction(nameof(Details), new { id });
        }
        var capacity = await db.AgencyPackages.Where(item => item.PackageId == packageId).Select(item => item.Capacity!.Value).SingleAsync(ct);
        var activity = new CoordinationRequest
        {
            RequestId = Guid.NewGuid(), PackageId = packageId, AgencyId = actor.AccountId, SupplierId = request.SupplierId,
            ServiceId = request.ServiceId, PlaceId = request.PlaceId, Activity = request.Activity, ActivityArabic = request.ActivityArabic,
            RequestDetails = request.Details, ActivityLocalTime = request.LocalTime, GroupSize = capacity, PerPerson = request.PerPerson,
            CurrencyCode = "JOD", QuotedMinor = request.QuotedMinor, QuoteExpiresUtc = request.QuoteExpiresUtc,
            Status = "Confirmed", AttachedDayNumber = choice.Day
        };
        db.CoordinationRequests.Add(activity);
        await db.SaveChangesAsync(ct);
        (request.Status, request.RequestId) = ("Added", activity.RequestId);
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
        TempData["HostingNotice"] = "Added to the package. Both sides sign the agreement next.";
        return LocalRedirect($"/agency/activity/{activity.RequestId}");
    }

    private async Task<Account?> Actor(string role, CancellationToken ct)
    {
        var user = await users.GetUserAsync(User);
        return user is null ? null : await db.Accounts.AsNoTracking().SingleOrDefaultAsync(row => row.AccountId == user.AccountId &&
            row.RoleCode == role && !row.IsSuspended && db.AccountReviews.Where(review => review.AccountId == row.AccountId)
                .OrderByDescending(review => review.CreatedUtc).Select(review => review.Status).FirstOrDefault() == "Approved", ct);
    }
}
