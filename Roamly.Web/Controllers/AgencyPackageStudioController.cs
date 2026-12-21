using System.Data;
using System.Globalization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Roamly.Web.Data;
using Roamly.Web.Data.Entities;
using Roamly.Web.Services.Catalog;
using Roamly.Web.Services.Hosting;

namespace Roamly.Web.Controllers;

[Authorize(Roles = "Agency,Supplier")]
[AutoValidateAntiforgeryToken]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
[Route("agencyDashboard/package-studio")]
public sealed class AgencyPackageStudioController(RoamlyDbContext db, UserManager<RoamlyIdentityUser> users) : Controller
{
    public sealed record Studio(PartnerProfile? Profile, List<Place> Places, List<AgencyPackage> Packages);
    public sealed record Editor(AgencyPackage Package, List<Place> Places, List<PartnerProfile> Suppliers);
    public sealed record DayInput(short Number, int DestinationId, string? Title, string? Details,
        string? Transport, string? Meals, string? Hotel, string? Reference, short? Rooms);
    public sealed record PublicDay(short Number, string Title, string Details, string? Place, string? Transport,
        string? Meals, string? Hotel, IReadOnlyList<string> Activities);
    public sealed record PublicPackage(Guid Id, string Title, string Description, string Agency, string Place, DateOnly Start, DateOnly End,
        short Capacity, string Audience, long PriceMinor, string Currency, byte Digits, string Pickup, string Dropoff, IReadOnlyList<PublicDay> Days, IReadOnlyList<PackageMedia> Media);
    public sealed record PackageMedia(string Kind, string Url);
    public sealed record ActivityThread(CoordinationRequest Request, bool IsAgency, List<HostingService.ChatMessage> Messages);

    private DateOnly TodayInJordan => DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, HostingService.JordanTime));
    private IQueryable<PartnerProfile> Partners(string role) => db.PartnerProfiles.Where(profile =>
        profile.ReviewStatus == "Approved" && profile.Account.RoleCode == role && !profile.Account.IsSuspended);
    private Task<List<Place>> Places(CancellationToken ct) =>
        db.Places.AsNoTracking().Where(row => row.IsActive).OrderBy(row => row.EnglishName).ToListAsync(ct);

    [Authorize(Roles = "Agency")]
    [HttpGet("")]
    public async Task<IActionResult> Index(CancellationToken ct)
    {
        var actor = await Actor(ct);
        if (actor is null) return Forbid();
        return View(new Studio(await Partners("Agency").AsNoTracking().SingleOrDefaultAsync(row => row.AccountId == actor.AccountId, ct),
            await Places(ct), await db.AgencyPackages.AsNoTracking().Where(row => row.AgencyId == actor.AccountId)
                .OrderByDescending(row => row.UpdatedUtc).ToListAsync(ct)));
    }

    [Authorize(Roles = "Agency")]
    [HttpPost("profile")]
    public async Task<IActionResult> Profile(string? name, string? registrationNumber, CancellationToken ct)
    {
        var actor = await Actor(ct);
        if (actor is null) return Forbid();
        name = name?.Trim();
        registrationNumber = registrationNumber?.Trim();
        if (!Valid(name, 160) || !Valid(registrationNumber, 100)) return Notice("Enter the agency name and license number.");
        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        if (!await db.PartnerProfiles.AnyAsync(row => row.AccountId == actor.AccountId, ct))
        {
            db.PartnerProfiles.Add(new PartnerProfile { AccountId = actor.AccountId, BusinessName = name!,
                RegistrationNumber = registrationNumber!, ReviewStatus = "Approved" });
            await db.SaveChangesAsync(ct);
        }
        await transaction.CommitAsync(ct);
        return Notice("Agency profile saved.");
    }

    [Authorize(Roles = "Agency")]
    [HttpPost("new")]
    public async Task<IActionResult> Create(string? title, string? description, int placeId, DateOnly start, DateOnly end,
        short capacity, string? audience, string? price, string? pickup, string? dropoff, CancellationToken ct)
    {
        var actor = await Actor(ct);
        if (actor is null) return Forbid();
        if (!await Partners("Agency").AnyAsync(row => row.AccountId == actor.AccountId, ct)) return Notice("Save your agency profile first.");
        if (!ModelState.IsValid || !Valid(title,160) || !Valid(description,2000) || start < TodayInJordan ||
            end < start || end.DayNumber - start.DayNumber >= 30 || capacity is < 1 or > 100 ||
            audience is not ("Local" or "Inbound" or "Both") || !Valid(pickup,200) || !Valid(dropoff,200) ||
            !Money(price, out var minor) || !await db.Places.AnyAsync(place => place.PlaceId == placeId && place.IsActive, ct))
            return Notice("Check the package details, future dates, pickup and price.");
        var package = new AgencyPackage { PackageId = Guid.NewGuid(), AgencyId = actor.AccountId, Title = title!.Trim(),
            Description = description!.Trim(), PlaceId = placeId, StartDate = start, EndDate = end, Capacity = capacity,
            Audience = audience, MeetingPoint = pickup!.Trim(), EndPoint = dropoff!.Trim(), CurrencyCode = "JOD", PriceMinor = minor, Status = "Draft" };
        db.AgencyPackages.Add(package);
        await db.SaveChangesAsync(ct);
        return RedirectToAction(nameof(Edit), new { id = package.PackageId });
    }

    [Authorize(Roles = "Agency")]
    [HttpGet("{id:guid}")]
    public async Task<IActionResult> Edit(Guid id, CancellationToken ct)
    {
        var actor = await Actor(ct);
        if (actor is null) return Forbid();
        var package = await db.AgencyPackages.AsNoTracking().Include(row => row.PackageDays)
            .Include(row => row.CoordinationRequests).ThenInclude(row => row.Supplier)
            .Include(row => row.OfferMedia)
            .SingleOrDefaultAsync(row => row.PackageId == id && row.AgencyId == actor.AccountId, ct);
        return package is null ? NotFound() : View(new Editor(package, await Places(ct),
            await Partners("Supplier").AsNoTracking().OrderBy(row => row.BusinessName).ToListAsync(ct)));
    }

    [Authorize(Roles = "Agency")]
    [HttpPost("{id:guid}/day")]
    public async Task<IActionResult> Day(Guid id, DayInput input, CancellationToken ct)
    {
        var actor = await Actor(ct);
        if (actor is null) return Forbid();
        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        var package = await Draft(id, actor.AccountId, ct);
        if (package?.StartDate is not DateOnly start || package.EndDate is not DateOnly end) return NotFound();
        if (!ModelState.IsValid || input.Number < 1 || input.Number > end.DayNumber - start.DayNumber + 1 ||
            !Valid(input.Title,160) || !Valid(input.Details,2000) || !Valid(input.Transport,500) ||
            input.Meals?.Length > 250 || input.Hotel?.Length > 180 || input.Reference?.Length > 160 ||
            (Any(input.Hotel, input.Reference, input.Rooms) &&
             (!Valid(input.Hotel,180) || !Valid(input.Reference,160) || input.Rooms is not (>= 1 and <= 100))) ||
            !await db.Places.AnyAsync(row => row.PlaceId == input.DestinationId && row.IsActive, ct))
            return Notice("Check the day, destination, transport and hotel confirmation.", id);
        var day = await db.PackageDays.SingleOrDefaultAsync(row => row.PackageId == id && row.DayNumber == input.Number, ct);
        var date = start.AddDays(input.Number - 1);
        if (day?.DestinationId != input.DestinationId && await db.CoordinationRequests.AnyAsync(row => row.PackageId == id &&
                row.ActivityLocalTime >= date.ToDateTime(TimeOnly.MinValue) &&
                row.ActivityLocalTime < date.AddDays(1).ToDateTime(TimeOnly.MinValue) &&
                row.Status != "Declined" && row.Status != "Cancelled", ct))
            return Notice("The activity request fixes this day's destination.", id);
        if (day is null) { day = new PackageDay { PackageId = id, DayNumber = input.Number }; db.PackageDays.Add(day); }
        day.DestinationId = input.DestinationId;
        day.Title = input.Title!.Trim(); day.Details = input.Details!.Trim(); day.TransportDetails = input.Transport!.Trim();
        day.Meals = input.Meals?.Trim(); day.HotelName = input.Hotel?.Trim();
        day.HotelReference = input.Reference?.Trim(); day.Rooms = input.Rooms;
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
        return Notice("Itinerary day saved.", id);
    }

    [Authorize(Roles = "Agency")]
    [HttpPost("{id:guid}/request")]
    public async Task<IActionResult> RequestActivity(Guid id, Guid supplierId, short day, string? activity, TimeOnly time,
        string? details, CancellationToken ct)
    {
        var actor = await Actor(ct);
        if (actor is null) return Forbid();
        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        var package = await Draft(id, actor.AccountId, ct);
        if (package?.StartDate is not DateOnly start || package.Capacity is not short guests) return NotFound();
        var savedDay = await db.PackageDays.SingleOrDefaultAsync(row => row.PackageId == id && row.DayNumber == day, ct);
        if (!ModelState.IsValid || day < 1 || savedDay?.DestinationId is not int placeId ||
            !Valid(activity,160) || details?.Length > 1500 ||
            !await Partners("Supplier").AnyAsync(row => row.AccountId == supplierId, ct))
            return Notice("Choose a saved day and an available supplier.", id);
        var request = new CoordinationRequest { RequestId = Guid.NewGuid(), PackageId = id, AgencyId = actor.AccountId,
            SupplierId = supplierId, PlaceId = placeId, Activity = activity!.Trim(), RequestDetails = details?.Trim(),
            ActivityLocalTime = start.AddDays(day - 1).ToDateTime(time), GroupSize = guests, CurrencyCode = "JOD", Status = "Pending" };
        db.CoordinationRequests.Add(request);
        await db.SaveChangesAsync(ct);
        db.Conversations.Add(new Conversation { ConversationKind = "Coordination", RequestId = request.RequestId,
            ConversationParticipants = [new() { AccountId = actor.AccountId }, new() { AccountId = supplierId }] });
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
        return Notice("Activity request sent.", id);
    }

    [Authorize(Roles = "Supplier")]
    [HttpGet("supplier")]
    public async Task<IActionResult> Supplier(CancellationToken ct)
    {
        var actor = await Actor(ct);
        if (actor is null) return Forbid();
        ViewData["HostedServices"] = await db.HostingRequests.AsNoTracking()
            .Where(row => row.SupplierId == actor.AccountId && row.Status == "Accepted" && row.ServiceId != null)
            .ToListAsync(ct);
        return View(await db.CoordinationRequests.AsNoTracking().Where(row => row.SupplierId == actor.AccountId)
            .Include(row => row.Agency).Include(row => row.Place).OrderBy(row => row.ActivityLocalTime).ToListAsync(ct));
    }

    [Authorize(Roles = "Supplier")]
    [HttpPost("supplier/{id:guid}")]
    public async Task<IActionResult> Quote(Guid id, string? price, string? reason, string? decision, Guid? hostedServiceId, CancellationToken ct)
    {
        var actor = await Actor(ct);
        if (actor is null) return Forbid();
        var pending = db.CoordinationRequests.Where(row => row.RequestId == id && row.SupplierId == actor.AccountId &&
            row.AgencyPackage.Status == "Draft" && (row.Status == "Pending" || row.Status == "NeedsDetails" || row.Status == "Quoted"));
        int count;
        if (decision == "Declined" && Valid(reason,500))
            count = await pending.ExecuteUpdateAsync(set => set.SetProperty(row => row.Status, "Declined")
                .SetProperty(row => row.Reason, reason!.Trim()), ct);
        else if (decision == "Quoted" && Money(price, out var amount))
        {
            var requested = await pending.AsNoTracking().SingleOrDefaultAsync(ct);
            if (requested is null) return NotFound();
            if (hostedServiceId is Guid serviceId)
            {
                var agreement = await db.HostingRequests.AsNoTracking().SingleOrDefaultAsync(row => row.ServiceId == serviceId &&
                    row.SupplierId == actor.AccountId && row.Status == "Accepted", ct);
                if (agreement is null || agreement.PartySize != requested.GroupSize || agreement.FeeMinor > amount ||
                    agreement.CurrencyCode != requested.CurrencyCode ||
                    TimeZoneInfo.ConvertTimeFromUtc(agreement.StartsUtc, HostingService.JordanTime) != requested.ActivityLocalTime ||
                    !await db.SupplierServices.AnyAsync(row => row.ServiceId == serviceId && row.PlaceId == requested.PlaceId, ct))
                {
                    TempData["HostingError"] = "The hosting agreement must match the activity date, time, destination and group.";
                    return RedirectToAction(nameof(Supplier));
                }
            }
            count = await pending.ExecuteUpdateAsync(set => set.SetProperty(row => row.Status, "Quoted")
                .SetProperty(row => row.ServiceId, hostedServiceId)
                .SetProperty(row => row.QuotedMinor, amount).SetProperty(row => row.QuoteExpiresUtc, DateTime.UtcNow.AddDays(2))
                .SetProperty(row => row.Reason, (string?)null), ct);
        }
        else count = 0;
        TempData["HostingNotice"] = count == 1 ? "Activity response saved." : "The response could not be saved. Check the price or reason.";
        return RedirectToAction(nameof(Supplier));
    }

    [Authorize(Roles = "Agency")]
    [HttpPost("{id:guid}/agreement")]
    public async Task<IActionResult> Agree(Guid id, Guid requestId, long quotedMinor, CancellationToken ct)
    {
        var actor = await Actor(ct);
        if (actor is null) return Forbid();
        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        var package = await Draft(id, actor.AccountId, ct);
        if (package?.StartDate is not DateOnly start) return NotFound();
        var request = await db.CoordinationRequests.AsNoTracking().SingleOrDefaultAsync(row => row.RequestId == requestId &&
            row.PackageId == id && row.AgencyId == actor.AccountId, ct);
        if (request is null) return NotFound();
        var day = checked((short)(DateOnly.FromDateTime(request.ActivityLocalTime).DayNumber - start.DayNumber + 1));
        if (!await db.PackageDays.AnyAsync(row => row.PackageId == id && row.DayNumber == day && row.DestinationId == request.PlaceId, ct))
            return Notice("The quoted activity no longer matches a saved day.", id);
        var changed = await db.CoordinationRequests.Where(row => row.RequestId == requestId && row.Status == "Quoted" &&
                row.QuotedMinor == quotedMinor && row.QuoteExpiresUtc > DateTime.UtcNow)
            .ExecuteUpdateAsync(set => set.SetProperty(row => row.Status, "Confirmed").SetProperty(row => row.AttachedDayNumber, day), ct);
        await transaction.CommitAsync(ct);
        return Notice(changed == 1 ? "Price agreed and activity added to the itinerary." : "The quote changed or expired. Review it before accepting.", id);
    }

    [Authorize(Roles = "Agency")]
    [HttpPost("{id:guid}/publish")]
    public async Task<IActionResult> Publish(Guid id, CancellationToken ct)
    {
        var actor = await Actor(ct);
        if (actor is null) return Forbid();
        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        var package = await Draft(id, actor.AccountId, ct);
        if (package?.StartDate is not DateOnly start || package.EndDate is not DateOnly end) return NotFound();
        var days = await db.PackageDays.AsNoTracking().Where(row => row.PackageId == id).OrderBy(row => row.DayNumber).ToListAsync(ct);
        var nights = end.DayNumber - start.DayNumber;
        if (start < TodayInJordan || days.Count != nights + 1 || days.Where((day, index) =>
                day.DayNumber != index + 1 || !Valid(day.TransportDetails,500) ||
                (index < nights && (!Valid(day.HotelName,180) || !Valid(day.HotelReference,160) || day.Rooms is not > 0))).Any())
            return Notice("Complete every day, including transport and confirmed hotels for overnight stays.", id);
        if (await db.CoordinationRequests.AnyAsync(row => row.PackageId == id && row.Status != "Confirmed" && row.Status != "Cancelled", ct))
            return Notice("Confirm every activity price or remove activities you will not include.", id);
        if (!await AgencyPackageAvailability.PaidAgencies(db, DateTime.UtcNow).AnyAsync(row => row.AccountId == actor.AccountId, ct))
            return Notice("Publishing requires paid registration and an active agency subscription.", id);
        package.Status = "Published"; package.UpdatedUtc = DateTime.UtcNow;
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
        return Notice("Package published.", id);
    }

    [HttpGet("activity/{id:guid}")]
    public async Task<IActionResult> Activity(Guid id, CancellationToken ct)
    {
        var actor = await Actor(ct);
        if (actor is null) return Forbid();
        var request = await db.CoordinationRequests.AsNoTracking().Include(row => row.Agency).Include(row => row.Supplier)
            .SingleOrDefaultAsync(row => row.RequestId == id && (row.AgencyId == actor.AccountId || row.SupplierId == actor.AccountId), ct);
        if (request is null) return NotFound();
        var conversation = Membership(id, actor.AccountId);
        var messages = await db.Messages.AsNoTracking().Where(row => conversation.Contains(row.ConversationId))
            .OrderByDescending(row => row.MessageId).Take(100).Select(row => new HostingService.ChatMessage(
                row.ConversationParticipant.Account.DisplayName, row.Body, row.SenderId == actor.AccountId)).ToListAsync(ct);
        messages.Reverse();
        return View(new ActivityThread(request, request.AgencyId == actor.AccountId, messages));
    }

    [HttpPost("activity/{id:guid}/messages")]
    public async Task<IActionResult> ActivityMessage(Guid id, string? body, CancellationToken ct)
    {
        var actor = await Actor(ct);
        if (actor is null) return Forbid();
        var conversation = await Membership(id, actor.AccountId).Select(key => (Guid?)key).SingleOrDefaultAsync(ct);
        if (conversation is null) return NotFound();
        if (Valid(body,2000))
        {
            db.Messages.Add(new Message { ConversationId = conversation.Value, SenderId = actor.AccountId, Body = body!.Trim() });
            await db.SaveChangesAsync(ct);
        }
        else TempData["HostingError"] = "Enter a message of up to 2,000 characters.";
        return RedirectToAction(nameof(Activity), new { id });
    }

    private IQueryable<Guid> Membership(Guid requestId, Guid actorId) =>
        from participant in db.ConversationParticipants
        join request in db.CoordinationRequests on participant.Conversation.RequestId equals request.RequestId
        where participant.AccountId == actorId && participant.Conversation.ConversationKind == "Coordination" &&
            request.RequestId == requestId && (request.AgencyId == actorId || request.SupplierId == actorId)
        select participant.ConversationId;

    [Authorize(Roles = "Agency")]
    [HttpPost("{id:guid}/remove-activity")]
    public async Task<IActionResult> RemoveActivity(Guid id, Guid requestId, CancellationToken ct)
    {
        var actor = await Actor(ct);
        if (actor is null) return Forbid();
        var changed = await db.CoordinationRequests.Where(row => row.RequestId == requestId && row.PackageId == id &&
            row.AgencyId == actor.AccountId && row.AgencyPackage.Status == "Draft" &&
            row.Status != "Confirmed" && row.Status != "Cancelled")
            .ExecuteUpdateAsync(set => set.SetProperty(row => row.Status, "Cancelled"), ct);
        return Notice(changed == 1 ? "Activity removed from this draft." : "An agreed activity cannot be removed.", id);
    }

    [Authorize(Roles = "Agency")]
    [HttpPost("{id:guid}/presentation")]
    public async Task<IActionResult> Presentation(Guid id, string? hotelCost, string? image, string? video, CancellationToken ct)
    {
        var actor = await Actor(ct);
        if (actor is null) return Forbid();
        image = image?.Trim();
        video = video?.Trim();
        var amount = 0L;
        if ((!string.IsNullOrWhiteSpace(hotelCost) && hotelCost != "0" && !Money(hotelCost, out amount)) ||
            !SafeMedia(image) || !SafeMedia(video))
            return Notice("Enter a valid hotel cost and HTTPS media links.", id);

        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        var package = await Draft(id, actor.AccountId, ct);
        if (package is null) return NotFound();
        package.HotelCostMinor = string.IsNullOrWhiteSpace(hotelCost) ? null : amount;
        var media = await db.OfferMedia.Where(row => row.PackageId == id && (row.SortOrder == 0 || row.SortOrder == 1)).ToListAsync(ct);
        foreach (var (kind, url, slot) in new[] { ("Image", image, (short)0), ("Video", video, (short)1) })
        {
            var existing = media.SingleOrDefault(row => row.SortOrder == slot);
            if (string.IsNullOrEmpty(url))
            {
                if (existing is not null) db.Remove(existing);
                continue;
            }
            if (existing is null)
            {
                existing = new OfferMedium { PackageId = id, SortOrder = slot };
                db.Add(existing);
            }
            existing.MediaKind = kind;
            existing.StorageKey = url;
        }
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
        return Notice("Package media and hotel cost saved.", id);
    }

    private static bool SafeMedia(string? url) => string.IsNullOrEmpty(url) ||
        (url.Length <= 450 && Uri.TryCreate(url, UriKind.Absolute, out var uri) &&
         uri.Scheme == "https" && string.IsNullOrEmpty(uri.UserInfo));

    [AllowAnonymous]
    [HttpGet("/jordan/packages")]
    [HttpGet("/jordan/offers")]
    public async Task<IActionResult> Public(string? destination, string? origin, byte? category, Guid? package, string? kind, [FromServices] SupplierCatalogService services, CancellationToken ct)
    {
        var catalog = AgencyPackageAvailability.Published(db, DateTime.UtcNow).AsNoTracking();
        var search = destination?.Trim();
        if (search?.EndsWith(", Jordan", StringComparison.OrdinalIgnoreCase) == true)
            search = search[..^8].TrimEnd();
        if (search is { Length: > 0 and <= 120 })
            catalog = catalog.Where(row => row.Title.Contains(search) || row.Place.EnglishName.Contains(search) ||
                row.Place.ArabicName.Contains(search) || row.Agency.BusinessName.Contains(search));
        if (string.Equals(origin, "local", StringComparison.OrdinalIgnoreCase))
            catalog = catalog.Where(row => row.Audience == "Both" || row.Audience == "Local");
        if (string.Equals(origin, "inbound", StringComparison.OrdinalIgnoreCase))
            catalog = catalog.Where(row => row.Audience == "Both" || row.Audience == "Inbound");
        if (category is byte categoryId)
            catalog = catalog.Where(row => row.Categories.Any(item => item.CategoryId == categoryId) ||
                row.CoordinationRequests.Any(activity => activity.Status == "Confirmed" &&
                    db.SupplierServices.Any(service => service.ServiceId == activity.ServiceId && service.Branch.CategoryId == categoryId)));
        if (package is Guid packageId)
            catalog = catalog.Where(row => row.PackageId == packageId);
        var allOffers = Request.Path.Equals("/jordan/offers");
        ViewData["AllOffers"] = allOffers;
        ViewData["Kind"] = kind;
        if (allOffers && kind != "packages")
        {
            var branchIds = category is null ? null : await db.ServiceBranches.Where(row => row.CategoryId == category)
                .Select(row => row.BranchId).ToListAsync(ct);
            ViewData["Services"] = (await services.PublicAsync(ct))
                .Where(item => branchIds == null || branchIds.Contains(item.BranchId))
                .Where(item => string.IsNullOrWhiteSpace(search) || search.Length > 120 ||
                    (item.Title + " " + item.Place + " " + item.Supplier).Contains(search, StringComparison.OrdinalIgnoreCase))
                .ToList();
        }
        if (allOffers && kind == "services")
            catalog = catalog.Where(_ => false);
        ViewData["Categories"] = await db.Categories.AsNoTracking().OrderBy(row => row.CategoryId).ToListAsync(ct);
        var packages = await catalog.OrderBy(row => row.StartDate).ThenBy(row => row.Title)
            .Select(row => new { row.PackageId, row.Title, row.Description, Agency = row.Agency.BusinessName, Place = row.Place.EnglishName,
                row.StartDate, row.EndDate, row.Capacity, row.Audience, row.PriceMinor, row.CurrencyCode,
                Digits = row.CurrencyCodeNavigation.MinorUnitDigits, row.MeetingPoint, row.EndPoint }).ToListAsync(ct);
        var ids = packages.Select(row => row.PackageId).ToArray();
        var days = await (from day in db.PackageDays.AsNoTracking()
            join place in db.Places on day.DestinationId equals place.PlaceId into locations
            from place in locations.DefaultIfEmpty()
            where ids.Contains(day.PackageId)
            orderby day.DayNumber
            select new { day.PackageId, day.DayNumber, day.Title, day.Details,
                Place = place == null ? null : place.EnglishName, day.TransportDetails, day.Meals, day.HotelName }).ToListAsync(ct);
        var activities = await db.CoordinationRequests.AsNoTracking().Where(row => ids.Contains(row.PackageId) && row.Status == "Confirmed")
            .OrderBy(row => row.ActivityLocalTime).Select(row => new { row.PackageId, row.AttachedDayNumber, row.Activity }).ToListAsync(ct);
        var media = await db.OfferMedia.AsNoTracking().Where(row => row.PackageId != null && ids.Contains(row.PackageId.Value))
            .OrderBy(row => row.SortOrder).Select(row => new { row.PackageId, row.MediaKind, row.StorageKey }).ToListAsync(ct);
        return View(packages.Select(row => new PublicPackage(row.PackageId, row.Title, row.Description, row.Agency, row.Place,
            row.StartDate!.Value, row.EndDate!.Value, row.Capacity!.Value, row.Audience!, row.PriceMinor, row.CurrencyCode, row.Digits,
            row.MeetingPoint!, row.EndPoint!, days.Where(day => day.PackageId == row.PackageId)
                .Select(day => new PublicDay(day.DayNumber, day.Title, day.Details, day.Place, day.TransportDetails, day.Meals, day.HotelName,
                    activities.Where(activity => activity.PackageId == row.PackageId && activity.AttachedDayNumber == day.DayNumber)
                        .Select(activity => activity.Activity).ToList())).ToList(),
            media.Where(item => item.PackageId == row.PackageId).Select(item => new PackageMedia(item.MediaKind, item.StorageKey)).ToList())).ToList());
    }

    private Task<AgencyPackage?> Draft(Guid id, Guid owner, CancellationToken ct) =>
        db.AgencyPackages.SingleOrDefaultAsync(row => row.PackageId == id && row.AgencyId == owner && row.Status == "Draft", ct);

    private async Task<Account?> Actor(CancellationToken ct)
    {
        var user = await users.GetUserAsync(User);
        if (user is null) return null;
        var role = User.IsInRole("Agency") ? "Agency" : "Supplier";
        return await db.Accounts.AsNoTracking().SingleOrDefaultAsync(row => row.AccountId == user.AccountId &&
            row.RoleCode == role && !row.IsSuspended && db.AccountReviews.Where(review => review.AccountId == row.AccountId)
                .OrderByDescending(review => review.CreatedUtc).Select(review => review.Status).FirstOrDefault() == "Approved", ct);
    }

    private IActionResult Notice(string message, Guid? id = null)
    {
        TempData["HostingNotice"] = message;
        return id is null ? RedirectToAction(nameof(Index)) : RedirectToAction(nameof(Edit), new { id });
    }

    private static bool Valid(string? text, int limit) => text?.Trim() is { Length: > 0 } value && value.Length <= limit;
    private static bool Any(string? hotel, string? reference, short? rooms) =>
        !string.IsNullOrWhiteSpace(hotel) || !string.IsNullOrWhiteSpace(reference) || rooms is not null;

    private static bool Money(string? input, out long minor)
    {
        minor = 0;
        if (!decimal.TryParse(input, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var amount) ||
            amount is <= 0 or > 100000 || amount * 1000 != decimal.Truncate(amount * 1000)) return false;
        minor = (long)(amount * 1000);
        return true;
    }
}
