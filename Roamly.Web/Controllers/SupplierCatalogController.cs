using System.Globalization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Roamly.Web.Data;
using Roamly.Web.Data.Entities;
using Roamly.Web.Services.Agreements;
using Roamly.Web.Services.Catalog;
using Roamly.Web.Services.Hosting;
using Roamly.Web.Services.Media;
using Roamly.Web.Services.AI;

namespace Roamly.Web.Controllers;

[Authorize(Roles = "Supplier")]
[AutoValidateAntiforgeryToken]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
[Route("supplier")]
public sealed class SupplierCatalogController(RoamlyDbContext db, UserManager<RoamlyIdentityUser> users,
    SupplierCatalogService catalog, HostingService hosting, ServiceOfferTranslator translator, PhotoStore photos) : Controller
{
    public sealed record Workspace(PartnerProfile? Profile, IReadOnlyList<Place> Places, IReadOnlyList<ServiceBranch> Branches,
        IReadOnlyList<SupplierCatalogService.CatalogItem> Services,
        IReadOnlyList<HostingService.RequestCard> AcceptedRequests,
        IReadOnlyList<PartnerBookings.Row> Bookings);
    public sealed record OfferInput(Guid? Id, string? Title, string? Description, int PlaceId, short BranchId,
        short Capacity, string? Price, string? PricingUnit, string? Availability);
    public sealed record DishPage(HostingService.RequestCard Request, IReadOnlyList<Place> Places, int? PlaceId, long LowestMinor);
    private const string OneLanguage = "Saved in your language. Save it again later to add the other language.";

    // Services, bookings and profile each have their own page, all read from the same workspace.
    [HttpGet("")]
    public Task<IActionResult> Index(CancellationToken ct) => WorkspacePage("Index", ct);

    [HttpGet("bookings")]
    public Task<IActionResult> Bookings(CancellationToken ct) => WorkspacePage("Bookings", ct);

    [HttpGet("profile")]
    public Task<IActionResult> ProfilePage(CancellationToken ct) => WorkspacePage("Profile", ct);

    private async Task<IActionResult> WorkspacePage(string view, CancellationToken ct)
    {
        var supplierId = await SupplierAsync(ct);
        if (supplierId is null) return Forbid();
        var id = supplierId.Value;
        var requests = await hosting.ListAsync(id, ct);
        var offers = await catalog.ListAsync(id, ct);
        await this.ShowArabicTitles(db, await db.Bookings.Where(row => row.PartnerId == id).Select(row => row.BookingId).ToListAsync(ct), ct);
        var accepted = requests.Where(row => row.Status == "Accepted" && row.ServiceId == null && row.StartsUtc > DateTime.UtcNow).ToList();
        var unsigned = await PartnerSignatures.UnsignedServices(db, offers.Select(offer => offer.Id).ToArray(), ct);
        foreach (var row in accepted) if (!await PartnerSignatures.HostingSigned(db, row.Id, ct)) unsigned.Add(row.Id);
        ViewData["Unsigned"] = unsigned;
        // Dishes a travel agency already has inside a package are not published on their own.
        ViewData["InPackage"] = (await db.CoordinationRequests.Where(row => row.SupplierId == id && row.ServiceId != null && (row.Status == "Confirmed" || row.Status == "Quoted") &&
            db.HostingRequests.Any(host => host.ServiceId == row.ServiceId)).Select(row => row.ServiceId!.Value).ToListAsync(ct)).ToHashSet();
        // What each dish pays its host, so its form can show the supplier's profit.
        ViewData["HostFees"] = requests.Where(row => row.ServiceId is not null).ToDictionary(row => row.ServiceId!.Value, row => row.FeeMinor);
        ViewData["Used"] = await UsedServices(id, ct);
        ViewData["Deletable"] = (await Deletable(id).Select(row => row.ServiceId).ToListAsync(ct)).ToHashSet();
        // Every service an agency has in a package, for the list's filter.
        ViewData["Packaged"] = (await db.CoordinationRequests.Where(row => row.SupplierId == id && row.ServiceId != null && (row.Status == "Confirmed" || row.Status == "Quoted"))
            .Select(row => row.ServiceId!.Value).ToListAsync(ct)).ToHashSet();
        return View(view, new Workspace(await catalog.Profiles(id).AsNoTracking().SingleOrDefaultAsync(ct),
            await NarrativePlaceOptions.Load(db, ct, offers.Select(offer => offer.PlaceId).Distinct().ToArray()),
            await db.ServiceBranches.AsNoTracking().Include(row => row.Category).OrderBy(row => row.CategoryId).ThenBy(row => row.BranchId).ToListAsync(ct),
            offers, accepted,
            await PartnerBookings.ListAsync(db, id, ct)));
    }

    [AllowAnonymous]
    [HttpGet("/experiences/local")]
    public IActionResult PublicCatalog() => LocalRedirect("/jordan/offers?kind=services");

    [HttpPost("profile")]
    public async Task<IActionResult> Profile(string? businessName, string? registrationNumber, string? phone, CancellationToken ct)
    {
        var id = await SupplierAsync(ct);
        if (id is null) return Forbid();
        businessName = businessName?.Trim();
        registrationNumber = registrationNumber?.Trim();
        phone = phone?.Trim();
        if (businessName is not { Length: > 0 and <= 160 } || phone?.Length > 32)
            return Feedback("Check your business name and contact number.", page: nameof(ProfilePage));

        await using var transaction = await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable, ct);
        var profile = await db.PartnerProfiles.SingleOrDefaultAsync(row => row.AccountId == id, ct);
        if (profile is null)
        {
            if (registrationNumber is not { Length: > 0 and <= 100 })
                return Feedback("Enter the registration number for your approved supplier account.", page: nameof(ProfilePage));
            profile = new PartnerProfile { AccountId = id.Value, RegistrationNumber = registrationNumber, ReviewStatus = "Approved" };
            db.PartnerProfiles.Add(profile);
        }
        if (profile.ReviewStatus != "Approved") return Forbid();
        profile.BusinessName = businessName;
        profile.ContactPhone = phone;
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
        return Feedback("Supplier profile saved.", true, nameof(ProfilePage));
    }

    [HttpPost("service")]
    [RequestSizeLimit(PhotoStore.MaxOfferRequest)]
    public async Task<IActionResult> Service(OfferInput input, IFormFile? media, bool removeMedia, CancellationToken ct)
    {
        var id = await SupplierAsync(ct);
        if (id is null) return Forbid();
        var service = input.Id is null ? new SupplierService { ServiceId = Guid.NewGuid(), SupplierId = id.Value, Status = "Draft" } :
            await catalog.Services(id.Value).SingleOrDefaultAsync(row => row.ServiceId == input.Id, ct);
        if (service is null || service.Status == "Archived") return NotFound();
        if (input.Id is not null && !string.Equals(service.CurrencyCode, "JOD", StringComparison.Ordinal))
            return Feedback("Only JOD offers can be edited in this workspace.");
        // One rule for every offer: once it is published, only its description, price and photo change.
        // A booked or agreed service stays that way for good, so it never turns into something else.
        var published = service.Status == "Published";
        var used = input.Id is not null && (await UsedServices(id.Value, ct)).Contains(service.ServiceId);
        var locked = published || used;
        if (locked && input.Title is not null)
            return Feedback(used ? "This service was already booked or agreed with an agency, so its name, area and group stay."
                : "This service is published now. Unpublish it first to change its name, area or group.");
        // A host's dish keeps the group size and the price per person that she agreed to.
        var dish = input.Id is null ? null : await db.HostingRequests.AsNoTracking().Where(row => row.ServiceId == input.Id)
            .Select(row => new { row.FeeMinor, row.PartySize }).SingleOrDefaultAsync(ct);
        var title = (locked ? service.Title : input.Title)?.Trim();
        var placeId = locked ? service.PlaceId : input.PlaceId;
        var branchId = input.Id is null ? input.BranchId : service.BranchId;
        var capacity = locked || dish is not null ? service.Capacity : input.Capacity;
        var unit = locked || dish is not null ? service.PricingUnit : input.PricingUnit;
        var description = input.Description?.Trim();
        var availability = input.Availability?.Trim();
        if (!ModelState.IsValid || title is not { Length: > 0 and <= 160 } ||
            description is not { Length: > 0 and <= 2000 } || availability?.Length > 500 ||
            unit is not ("Person" or "Group" or "Vehicle") || (!locked && capacity is null or < 1 or > 100) ||
            !TryPrice(input.Price, out var price) ||
            (!locked && !await db.Places.AnyAsync(row => row.PlaceId == placeId && row.IsActive, ct)) ||
            !await db.ServiceBranches.AnyAsync(row => row.BranchId == branchId, ct))
            return Feedback("Check the service details and price.");
        if (!await catalog.Profiles(id.Value).AnyAsync(ct)) return Feedback("Save your supplier profile first.");
        if (dish is not null && price < LowestPrice(dish.FeeMinor, dish.PartySize)) return Feedback(LowPrice);
        var uploaded = media is null ? null : await photos.SaveOfferAsync(media, ct);
        if (media is not null && uploaded is null) return Feedback(WrongFile);

        // A new service has no availability field; what was saved before stays until its owner changes it.
        var (texts, complete) = await translator.BothAsync(ct,
            new("title", locked ? null : title, 160, service.Title, service.TitleArabic),
            new("description", description, 2000, service.Description, service.DescriptionArabic),
            new("availability", Request.Form.ContainsKey("availability") ? availability : service.AvailabilityNotes, 500, service.AvailabilityNotes, service.AvailabilityArabic));
        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        if (!locked) (service.Title, service.TitleArabic) = (texts["title"].English!, texts["title"].Arabic);
        (service.Description, service.DescriptionArabic) = (texts["description"].English!, texts["description"].Arabic);
        (service.AvailabilityNotes, service.AvailabilityArabic) = (texts["availability"].English, texts["availability"].Arabic);
        service.PlaceId = placeId;
        service.BranchId = branchId;
        service.Capacity = capacity;
        service.CurrencyCode = "JOD";
        service.PriceMinor = price;
        service.PricingUnit = unit;
        service.UpdatedUtc = DateTime.UtcNow;
        if (input.Id is null) db.SupplierServices.Add(service);
        await db.SaveChangesAsync(ct);
        var shown = await db.OfferMedia.SingleOrDefaultAsync(row => row.ServiceId == service.ServiceId && row.SortOrder == 0, ct);
        var previous = shown?.StorageKey;
        if (uploaded is not null)
        {
            if (shown is null) db.OfferMedia.Add(shown = new OfferMedium { ServiceId = service.ServiceId });
            shown.StorageKey = uploaded;
            shown.MediaKind = PhotoStore.IsVideo(uploaded) ? "Video" : "Image";
        }
        else if (removeMedia && shown is not null) db.OfferMedia.Remove(shown);
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
        if (uploaded is not null || removeMedia) photos.DeleteOffer(previous);
        TempData["HostingNotice"] = !complete ? OneLanguage : input.Id is null ? "Service saved as a draft." : "Service saved.";
        return LocalRedirect($"/supplier#service-{service.ServiceId}");
    }

    /// <summary>The host accepted and both signed: this page turns her dish into a service.</summary>
    [HttpGet("dish/{requestId:guid}")]
    public async Task<IActionResult> Dish(Guid requestId, CancellationToken ct)
    {
        var id = await SupplierAsync(ct);
        if (id is null) return Forbid();
        if (await hosting.FindAsync(id.Value, requestId, ct) is not { } request) return NotFound();
        if (request.ServiceId is Guid ready) return LocalRedirect($"/supplier#service-{ready}");
        if (request.Status != "Accepted" || request.StartsUtc <= DateTime.UtcNow || !await PartnerSignatures.HostingSigned(db, requestId, ct))
            return LocalRedirect($"/hosting/{requestId}");
        if (!await catalog.Profiles(id.Value).AnyAsync(ct)) return Feedback("Save your supplier profile first.", page: nameof(ProfilePage));
        var host = await db.HostingRequests.Where(row => row.Id == requestId).Select(row => row.HostId).SingleAsync(ct);
        // The area was agreed with the request; older requests start from her home area.
        var area = request.PlaceId ?? (await hosting.HostsAsync(ct, host)).SingleOrDefault()?.PlaceId;
        var places = await NarrativePlaceOptions.Load(db, ct, area is int chosen ? [chosen] : []);
        if (request.PlaceId is int agreedPlace) places = places.Where(place => place.PlaceId == agreedPlace).ToList();
        return View(new DishPage(request, places, area,
            LowestPrice(request.FeeMinor, request.PartySize)));
    }

    [HttpPost("dish/{requestId:guid}")]
    [RequestSizeLimit(PhotoStore.MaxOfferRequest)]
    public async Task<IActionResult> Dish(Guid requestId, int placeId, string? description,
        string? price, IFormFile? media, string? title, CancellationToken ct)
    {
        var id = await SupplierAsync(ct);
        if (id is null) return Forbid();
        description = description?.Trim();
        if (description is not { Length: > 0 and <= 2000 } || title?.Trim() is not { Length: > 0 and <= 160 } cleanTitle ||
            !TryPrice(price, out var amount))
            return DishFeedback("Check the name, description and price.");
        if (!await db.HostingRequests.AnyAsync(row => row.Id == requestId && row.SupplierId == id && row.Status == "Accepted"
            && row.ServiceId == null && row.StartsUtc > DateTime.UtcNow, ct)) return NotFound();
        if (!await PartnerSignatures.HostingSigned(db, requestId, ct))
            return DishFeedback("You and the host must both sign the agreement first.");
        // The traveler's payment must cover the host's full fee after Roamly's 20%.
        var agreed = await db.HostingRequests.Where(row => row.Id == requestId).Select(row => new { row.FeeMinor, row.PartySize, row.PlaceId }).SingleAsync(ct);
        placeId = agreed.PlaceId ?? placeId;
        if (amount < LowestPrice(agreed.FeeMinor, agreed.PartySize)) return DishFeedback(LowPrice);
        var uploaded = media is null ? null : await photos.SaveOfferAsync(media, ct);
        if (media is not null && uploaded is null) return DishFeedback(WrongFile);
        var (texts, complete) = await translator.BothAsync(ct, new("title", cleanTitle, 160), new("description", description, 2000));
        var service = await catalog.DraftFromHostingAsync(id.Value, requestId, placeId, texts["description"].English!, amount,
            uploaded, ct, texts["title"].Arabic!, texts["description"].Arabic!, texts["title"].English!);
        if (service is null) photos.DeleteOffer(uploaded);
        if (service is null) return DishFeedback("Check that the hosting request is accepted and upcoming, and that your supplier profile and area are saved.");
        TempData["HostingNotice"] = complete ? "The dish is now a draft service. Publish it, or leave it for a travel agency's package." : OneLanguage;
        return LocalRedirect($"/supplier#service-{service}");

        IActionResult DishFeedback(string message)
        {
            TempData["HostingError"] = message;
            return LocalRedirect($"/supplier/dish/{requestId}");
        }
    }

    private const string WrongFile = "Choose a JPG, PNG or WebP photo under 5 MB, or an MP4 or WebM video under 20 MB.";
    private const string LowPrice = "This price does not cover the host's fee and Roamly's 20% commission. Raise the price per person.";

    /// <summary>The lowest price per person whose 80% still pays the host's full fee.</summary>
    public static long LowestPrice(long fee, short guests) => (fee * 10 + guests * 8 - 1) / (guests * 8);

    [HttpPost("publication")]
    public async Task<IActionResult> Publication(Guid serviceId, bool publish, CancellationToken ct)
    {
        var id = await SupplierAsync(ct);
        if (id is null) return Forbid();
        var changed = await catalog.SetPublicationAsync(id.Value, serviceId, publish, ct);
        Feedback(!changed && publish && await PartnerSignatures.Missing(db, "service", serviceId, ct) ? "You and the host must both sign the agreement first."
            : !changed && publish && await PartnerSignatures.InsidePackage(db, serviceId, null, ct) ? "This dish is already inside a travel agency's package, so it is not sold on its own."
            : !changed ? "Publishing requires paid registration, an active subscription and an available service."
            : publish ? "Service published." : "Service unpublished.", changed);
        return LocalRedirect($"/supplier#service-{serviceId}");
    }

    [HttpPost("delete")]
    public async Task<IActionResult> Delete(Guid serviceId, CancellationToken ct)
    {
        var id = await SupplierAsync(ct);
        if (id is null) return Forbid();
        if (!await Deletable(id.Value).AnyAsync(row => row.ServiceId == serviceId, ct))
            return Feedback("Only a draft that nothing is linked to can be deleted.");
        var media = db.OfferMedia.Where(row => row.ServiceId == serviceId);
        var files = await media.Select(row => row.StorageKey).ToListAsync(ct);
        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        await media.ExecuteDeleteAsync(ct);
        await db.SupplierServices.Where(row => row.ServiceId == serviceId).ExecuteDeleteAsync(ct);
        await transaction.CommitAsync(ct);
        foreach (var file in files) photos.DeleteOffer(file);
        return Feedback("Draft deleted.", true);
    }

    /// <summary>Drafts with no booking, hosting agreement, agency request or chat: nobody else loses anything when one goes.</summary>
    private IQueryable<SupplierService> Deletable(Guid supplierId) => db.SupplierServices.Where(row => row.SupplierId == supplierId && row.Status == "Draft" &&
        !db.Bookings.Any(booking => booking.ServiceId == row.ServiceId) && !db.CoordinationRequests.Any(request => request.ServiceId == row.ServiceId) &&
        !db.HostingRequests.Any(request => request.ServiceId == row.ServiceId) && !db.Conversations.Any(chat => chat.ServiceId == row.ServiceId));

    /// <summary>The supplier's services that a traveler booked or a travel agency has a price or agreement for.</summary>
    private async Task<HashSet<Guid>> UsedServices(Guid supplierId, CancellationToken ct) =>
        (await db.SupplierServices.Where(row => row.SupplierId == supplierId &&
                (db.Bookings.Any(booking => booking.ServiceId == row.ServiceId) || db.CoordinationRequests.Any(request =>
                    request.ServiceId == row.ServiceId && (request.Status == "Confirmed" || request.Status == "Quoted"))))
            .Select(row => row.ServiceId).ToListAsync(ct)).ToHashSet();

    private async Task<Guid?> SupplierAsync(CancellationToken ct)
    {
        var user = await users.GetUserAsync(User);
        if (user is null) return null;
        return await db.Accounts.Where(account => account.AccountId == user.AccountId && account.RoleCode == "Supplier" &&
                !account.IsSuspended && db.AccountReviews.Where(row => row.AccountId == account.AccountId)
                    .OrderByDescending(row => row.CreatedUtc).Select(row => row.Status).FirstOrDefault() == "Approved")
            .Select(row => (Guid?)row.AccountId).SingleOrDefaultAsync(ct);
    }

    private IActionResult Feedback(string message, bool saved = false, string page = nameof(Index))
    {
        TempData[saved ? "HostingNotice" : "HostingError"] = message;
        return RedirectToAction(page);
    }

    private static bool TryPrice(string? input, out long minor)
    {
        minor = 0;
        if (!decimal.TryParse(input, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var amount) ||
            amount is <= 0 or > 100000 || amount * 1000 != decimal.Truncate(amount * 1000)) return false;
        minor = (long)(amount * 1000);
        return true;
    }
}
