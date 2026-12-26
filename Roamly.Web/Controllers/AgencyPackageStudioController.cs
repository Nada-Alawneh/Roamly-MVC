using System.Data;
using System.Globalization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Roamly.Web.Data;
using Roamly.Web.Data.Entities;
using Roamly.Web.Services.Agreements;
using Roamly.Web.Services.AI;
using Roamly.Web.Services.Catalog;
using Roamly.Web.Services.Media;
using Roamly.Web.Services.Hosting;
using Roamly.Web.Services.Itineraries;

namespace Roamly.Web.Controllers;

[Authorize(Roles = "Agency,Supplier")]
[AutoValidateAntiforgeryToken]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
[Route("agency")]
public sealed class AgencyPackageStudioController(RoamlyDbContext db, UserManager<RoamlyIdentityUser> users, ServiceOfferTranslator translator, PhotoStore photos) : Controller
{
    private const string OneLanguage = "Saved in your language. Save it again later to add the other language.";
    public sealed record Studio(PartnerProfile? Profile, List<Place> Places, List<AgencyPackage> Packages, List<PartnerBookings.Row> Bookings);
    public sealed record Editor(AgencyPackage Package, List<Place> Places, List<PartnerProfile> Suppliers);
    public sealed record DayInput(short Number, int DestinationId, string? Title, string? Details,
        string? Transport, string? Meals, string? Hotel, string? Reference, short? Rooms, string? Rate);
    public sealed record ActivityThread(CoordinationRequest Request, bool IsAgency, List<ConversationAccess.ChatLine> Messages);

    private DateOnly TodayInJordan => DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, HostingService.JordanTime));
    private IQueryable<PartnerProfile> Partners(string role) => db.PartnerProfiles.Where(profile =>
        profile.ReviewStatus == "Approved" && profile.Account.RoleCode == role && !profile.Account.IsSuspended);

    // Packages, reservations and profile each have their own page, all read from the same studio.
    [Authorize(Roles = "Agency")]
    [HttpGet("packages")]
    public Task<IActionResult> Packages(CancellationToken ct) => StudioPage("Packages", ct);

    [Authorize(Roles = "Agency")]
    [HttpGet("bookings")]
    public Task<IActionResult> Bookings(CancellationToken ct) => StudioPage("Bookings", ct);

    [Authorize(Roles = "Agency")]
    [HttpGet("profile")]
    public Task<IActionResult> ProfilePage(CancellationToken ct) => StudioPage("Profile", ct);

    private async Task<IActionResult> StudioPage(string view, CancellationToken ct)
    {
        var actor = await Actor(ct);
        if (actor is null) return Forbid();
        await this.ShowArabicTitles(db, await db.Bookings.Where(row => row.PartnerId == actor.AccountId).Select(row => row.BookingId).ToListAsync(ct), ct);
        return View(view, new Studio(await Partners("Agency").AsNoTracking().SingleOrDefaultAsync(row => row.AccountId == actor.AccountId, ct),
            await NarrativePlaceOptions.Load(db, ct), await db.AgencyPackages.AsNoTracking().Include(row => row.OfferMedia).Include(row => row.Place).Where(row => row.AgencyId == actor.AccountId)
                .OrderByDescending(row => row.UpdatedUtc).ToListAsync(ct),
            await PartnerBookings.ListAsync(db, actor.AccountId, ct)));
    }

    [Authorize(Roles = "Agency")]
    [HttpPost("profile")]
    public async Task<IActionResult> Profile(string? name, string? registrationNumber, string? phone, CancellationToken ct)
    {
        var actor = await Actor(ct);
        if (actor is null) return Forbid();
        name = name?.Trim();
        registrationNumber = registrationNumber?.Trim();
        phone = phone?.Trim();
        if (!Valid(name, 160) || !Valid(phone, 32)) return Notice("Enter the agency name and contact number.", page: nameof(ProfilePage));
        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        var profile = await db.PartnerProfiles.SingleOrDefaultAsync(row => row.AccountId == actor.AccountId, ct);
        if (profile is null)
        {
            if (!Valid(registrationNumber, 100)) return Notice("Enter the agency name and license number.", page: nameof(ProfilePage));
            db.PartnerProfiles.Add(new PartnerProfile { AccountId = actor.AccountId, BusinessName = name!, ContactPhone = phone,
                RegistrationNumber = registrationNumber!, ReviewStatus = "Approved" });
        }
        else { profile.BusinessName = name!; profile.ContactPhone = phone; }
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
        return Notice("Agency profile saved.", page: nameof(ProfilePage));
    }

    [Authorize(Roles = "Agency")]
    [HttpPost("new")]
    public async Task<IActionResult> Create(string? title, string? description, int placeId, DateOnly start, DateOnly end,
        short capacity, string? audience, string? price, string? pickup, string? dropoff, CancellationToken ct)
    {
        var actor = await Actor(ct);
        if (actor is null) return Forbid();
        if (!await Partners("Agency").AnyAsync(row => row.AccountId == actor.AccountId, ct)) return Notice("Save your agency profile first.", page: nameof(ProfilePage));
        if (!ModelState.IsValid || !Valid(title,160) || !Valid(description,2000) || start <= TodayInJordan ||
            end < start || end.DayNumber - start.DayNumber >= 30 || capacity is < 1 or > 100 ||
            audience is not ("Local" or "Inbound" or "Both") || !Valid(pickup,200) || !Valid(dropoff,200) ||
            !Money(price, out var minor) || !await db.Places.AnyAsync(place => place.PlaceId == placeId && place.IsActive, ct))
            return Notice("Check the package details, future dates, pickup and price.", page: nameof(Packages));
        var (texts, complete) = await DetailTexts(null, title, description, pickup, dropoff, ct);
        var package = new AgencyPackage { PackageId = Guid.NewGuid(), AgencyId = actor.AccountId, PlaceId = placeId, StartDate = start, EndDate = end,
            Capacity = capacity, Audience = audience, CurrencyCode = "JOD", PriceMinor = minor, Status = "Draft" };
        Write(package, texts);
        db.AgencyPackages.Add(package);
        await db.SaveChangesAsync(ct);
        if (!complete) return Notice(OneLanguage, package.PackageId);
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
        ViewData["SignedByBoth"] = await SignedByBoth(id, ct);
        ViewData["MyTurn"] = await db.CoordinationRequests.AnyAsync(row => row.PackageId == id && row.Status == "Confirmed" &&
            !db.AgreementSignatures.Any(sign => sign.AgreementKind == "activity" && sign.AgreementId == row.RequestId && sign.SignerId == actor.AccountId), ct);
        return package is null ? NotFound() : View(new Editor(package, await NarrativePlaceOptions.Load(db, ct,
                package.PackageDays.Where(day => day.DestinationId.HasValue).Select(day => day.DestinationId!.Value)
                    .Append(package.PlaceId).Distinct().ToArray()),
            await Partners("Supplier").AsNoTracking().OrderBy(row => row.BusinessName).ToListAsync(ct)));
    }

    // Dates, destination and group size stay as created: the saved days and the supplier prices depend on them.
    [Authorize(Roles = "Agency")]
    [HttpPost("{id:guid}/details")]
    public async Task<IActionResult> Details(Guid id, string? title, string? description, string? audience, string? price, string? pickup,
        string? dropoff, CancellationToken ct)
    {
        var actor = await Actor(ct);
        if (actor is null) return Forbid();
        if (!Valid(title,160) || !Valid(description,2000) || audience is not ("Local" or "Inbound" or "Both") ||
            !Valid(pickup,200) || !Valid(dropoff,200) || !Money(price, out var minor))
            return Notice("Check the package details, pickup and price.", id);
        // Translation can take a while, so it finishes before the package is locked for saving.
        var saved = await db.AgencyPackages.AsNoTracking().SingleOrDefaultAsync(row => row.PackageId == id && row.AgencyId == actor.AccountId && row.Status == "Draft", ct);
        if (saved is null) return NotFound();
        var (texts, complete) = await DetailTexts(saved, title, description, pickup, dropoff, ct);
        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        var package = await Draft(id, actor.AccountId, ct);
        if (package is null) return NotFound();
        Write(package, texts);
        package.Audience = audience; package.PriceMinor = minor;
        package.UpdatedUtc = DateTime.UtcNow;
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
        return Notice(complete ? "Package details saved." : OneLanguage, id);
    }

    /// <summary>One rule for every offer: once it is published, only its description, price and photos change.</summary>
    [Authorize(Roles = "Agency")]
    [HttpPost("{id:guid}/published")]
    public async Task<IActionResult> PublishedDetails(Guid id, string? description, string? price, CancellationToken ct)
    {
        var actor = await Actor(ct);
        if (actor is null) return Forbid();
        if (!Valid(description, 2000) || !Money(price, out var minor)) return Notice("Check the description and price.", id);
        var saved = await db.AgencyPackages.AsNoTracking().SingleOrDefaultAsync(row => row.PackageId == id && row.AgencyId == actor.AccountId && row.Status == "Published", ct);
        if (saved is null) return NotFound();
        if (!await PriceCovers(id, minor, ct)) return Notice(LowPrice, id);
        var (texts, complete) = await translator.BothAsync(ct, new ServiceOfferTranslator.Field("description", description, 2000, saved.Description, saved.DescriptionArabic));
        await db.AgencyPackages.Where(row => row.PackageId == id && row.AgencyId == actor.AccountId && row.Status == "Published")
            .ExecuteUpdateAsync(set => set.SetProperty(row => row.Description, texts["description"].English)
                .SetProperty(row => row.DescriptionArabic, texts["description"].Arabic).SetProperty(row => row.PriceMinor, minor)
                .SetProperty(row => row.UpdatedUtc, DateTime.UtcNow), ct);
        return Notice(complete ? "Package details saved." : OneLanguage, id);
    }

    private const string LowPrice = "The package price does not cover its activities, hotels and Roamly's 20% commission. Raise the price per person.";

    /// <summary>The package price must pay every agreed activity and the hotels after Roamly's 20%, or travelers could sign and then fail to pay.</summary>
    private async Task<bool> PriceCovers(Guid id, long price, CancellationToken ct)
    {
        var activities = await db.CoordinationRequests.Where(row => row.PackageId == id && row.Status == "Confirmed")
            .Select(row => new { row.QuotedMinor, row.GroupSize, row.PerPerson }).ToListAsync(ct);
        // One group price fixes the size of the whole booking. Otherwise every price is compared for a single traveler.
        var travelers = activities.Where(row => !row.PerPerson).Select(row => (long)row.GroupSize).DefaultIfEmpty(1).Min();
        // Hotels are booked for a full group, so each traveler carries an equal part.
        var stay = await db.AgencyPackages.Where(row => row.PackageId == id).Select(row => new { row.HotelCostMinor, row.Capacity }).SingleAsync(ct);
        var hotels = stay.Capacity > 0 ? (stay.HotelCostMinor ?? 0) * travelers / stay.Capacity.Value : 0;
        return activities.Sum(row => (row.QuotedMinor ?? 0) * (row.PerPerson ? travelers : 1)) + hotels <= price * travelers * 8 / 10;
    }

    private Task<(IReadOnlyDictionary<string, ServiceOfferTranslator.Both> Texts, bool Complete)> DetailTexts(AgencyPackage? saved,
        string? title, string? description, string? pickup, string? dropoff, CancellationToken ct) => translator.BothAsync(ct,
            new("title", title, 160, saved?.Title, saved?.TitleArabic), new("description", description, 2000, saved?.Description, saved?.DescriptionArabic),
            new("pickup", pickup, 200, saved?.MeetingPoint, saved?.PickupArabic), new("dropoff", dropoff, 200, saved?.EndPoint, saved?.DropoffArabic));

    private static void Write(AgencyPackage package, IReadOnlyDictionary<string, ServiceOfferTranslator.Both> texts)
    {
        (package.Title, package.TitleArabic) = (texts["title"].English!, texts["title"].Arabic);
        (package.Description, package.DescriptionArabic) = (texts["description"].English!, texts["description"].Arabic);
        (package.MeetingPoint, package.PickupArabic) = (texts["pickup"].English!, texts["pickup"].Arabic);
        (package.EndPoint, package.DropoffArabic) = (texts["dropoff"].English!, texts["dropoff"].Arabic);
    }

    [Authorize(Roles = "Agency")]
    [HttpPost("{id:guid}/day")]
    public async Task<IActionResult> Day(Guid id, DayInput input, CancellationToken ct)
    {
        var actor = await Actor(ct);
        if (actor is null) return Forbid();
        var saved = await db.PackageDays.AsNoTracking().SingleOrDefaultAsync(row => row.PackageId == id && row.DayNumber == input.Number && row.Package.AgencyId == actor.AccountId, ct);
        var (texts, complete) = await translator.BothAsync(ct,
            new("title", Within(input.Title,160), 160, saved?.Title, saved?.TitleArabic), new("details", Within(input.Details,2000), 2000, saved?.Details, saved?.DetailsArabic),
            new("transport", Within(input.Transport,500), 500, saved?.TransportDetails, saved?.TransportArabic), new("meals", Within(input.Meals,250), 250, saved?.Meals, saved?.MealsArabic));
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
        (day.Title, day.TitleArabic) = (texts["title"].English!, texts["title"].Arabic);
        (day.Details, day.DetailsArabic) = (texts["details"].English!, texts["details"].Arabic);
        (day.TransportDetails, day.TransportArabic) = (texts["transport"].English!, texts["transport"].Arabic);
        (day.Meals, day.MealsArabic) = (texts["meals"].English, texts["meals"].Arabic);
        day.HotelName = input.Hotel?.Trim();
        day.HotelReference = input.Reference?.Trim(); day.Rooms = input.Rooms;
        day.HotelRateMinor = day.HotelName is not null && Money(input.Rate, out var rate) ? rate : null;
        await db.SaveChangesAsync(ct);
        package.HotelCostMinor = await db.PackageDays.Where(row => row.PackageId == id).SumAsync(row => (row.HotelRateMinor ?? 0) * (row.Rooms ?? 0), ct);
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
        return Notice(complete ? "Itinerary day saved." : OneLanguage, id);
    }

    [Authorize(Roles = "Agency")]
    [HttpPost("{id:guid}/request")]
    public async Task<IActionResult> RequestActivity(Guid id, Guid supplierId, short day, string? activity, TimeOnly time,
        string? details, CancellationToken ct, bool perPerson = true)
    {
        var actor = await Actor(ct);
        if (actor is null) return Forbid();
        var (texts, _) = await translator.BothAsync(ct, new ServiceOfferTranslator.Field("activity", Within(activity,160), 160));
        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        var package = await Draft(id, actor.AccountId, ct);
        if (package?.StartDate is not DateOnly start || package.Capacity is not short guests) return NotFound();
        var savedDay = await db.PackageDays.SingleOrDefaultAsync(row => row.PackageId == id && row.DayNumber == day, ct);
        if (!ModelState.IsValid || day < 1 || savedDay?.DestinationId is not int placeId ||
            !Valid(activity,160) || details?.Length > 1500 ||
            !await Partners("Supplier").AnyAsync(row => row.AccountId == supplierId, ct))
            return Notice("Choose a saved day and an available supplier.", id);
        var request = new CoordinationRequest { RequestId = Guid.NewGuid(), PackageId = id, AgencyId = actor.AccountId,
            SupplierId = supplierId, PlaceId = placeId, Activity = texts["activity"].English!, RequestDetails = details?.Trim(),
            ActivityArabic = texts["activity"].Arabic,
            ActivityLocalTime = start.AddDays(day - 1).ToDateTime(time), GroupSize = guests, PerPerson = perPerson, CurrencyCode = "JOD", Status = "Pending" };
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
        ViewData["SignedByBoth"] = (await db.AgreementSignatures.Where(row => row.AgreementKind == "activity")
            .GroupBy(row => row.AgreementId).Where(group => group.Count() >= 2).Select(group => group.Key).ToListAsync(ct)).ToHashSet();
        // Requests that are not in a package yet are listed with them; an added one already shows as its activity.
        ViewData["Inquiries"] = await SupplierInquiries.ListAsync(db, db.SupplierInquiries.Where(row => row.SupplierId == actor.AccountId &&
            (row.Status != "Added" || db.CoordinationRequests.Any(item => item.RequestId == row.RequestId && item.Status == "Cancelled"))), ct);
        return View(await db.CoordinationRequests.AsNoTracking().Where(row => row.SupplierId == actor.AccountId)
            .Include(row => row.Agency).Include(row => row.Place).Include(row => row.AgencyPackage).OrderBy(row => row.ActivityLocalTime).ToListAsync(ct));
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
                if (agreement is null || requested.PerPerson || agreement.PartySize != requested.GroupSize || agreement.FeeMinor > amount ||
                    agreement.CurrencyCode != requested.CurrencyCode ||
                    TimeZoneInfo.ConvertTimeFromUtc(agreement.StartsUtc, HostingService.JordanTime) != requested.ActivityLocalTime ||
                    !await db.SupplierServices.AnyAsync(row => row.ServiceId == serviceId && row.PlaceId == requested.PlaceId, ct))
                {
                    TempData["HostingError"] = "The hosting agreement must match the activity date, time, destination and group.";
                    return RedirectToAction(nameof(Activity), new { id });
                }
                if (await db.SupplierServices.AnyAsync(row => row.ServiceId == serviceId && row.Status == "Published", ct) || await PartnerSignatures.InsidePackage(db, serviceId, id, ct))
                {
                    TempData["HostingError"] = "This dish is already offered elsewhere. Unpublish it from Services first, or choose another one.";
                    return RedirectToAction(nameof(Activity), new { id });
                }
                if (!await PartnerSignatures.HostingSigned(db, agreement.Id, ct))
                {
                    TempData["HostingError"] = "You and the host must both sign the agreement first.";
                    return RedirectToAction(nameof(Activity), new { id });
                }
            }
            count = await pending.ExecuteUpdateAsync(set => set.SetProperty(row => row.Status, "Quoted")
                .SetProperty(row => row.ServiceId, hostedServiceId)
                .SetProperty(row => row.QuotedMinor, amount).SetProperty(row => row.QuoteExpiresUtc, DateTime.UtcNow.AddDays(2))
                .SetProperty(row => row.Reason, (string?)null), ct);
        }
        else count = 0;
        TempData["HostingNotice"] = count == 1 ? "Activity response saved." : "The response could not be saved. Check the price or reason.";
        return RedirectToAction(nameof(Activity), new { id });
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
        if (changed == 1)
        {
            TempData["HostingNotice"] = "Price agreed and activity added to the itinerary.";
            return RedirectToAction(nameof(Activity), new { id = requestId });
        }
        return Notice("The quote changed or expired. Review it before accepting.", id);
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
        if (start <= TodayInJordan) return Notice("The start date has come. Travelers need at least one day to sign and pay.", id);
        if (days.Count != nights + 1 || days.Where((day, index) =>
                day.DayNumber != index + 1 || !Valid(day.TransportDetails,500) ||
                (index < nights && (!Valid(day.HotelName,180) || !Valid(day.HotelReference,160) || day.Rooms is not > 0))).Any())
            return Notice("Complete every day, including transport and confirmed hotels for overnight stays.", id);
        if (await db.CoordinationRequests.AnyAsync(row => row.PackageId == id && row.Status != "Confirmed" && row.Status != "Cancelled", ct))
            return Notice("Confirm every activity price or remove activities you will not include.", id);
        // The supplier's price is a promise from both sides, so travelers cannot buy the package before both have signed it.
        if (await PartnerSignatures.Missing(db, "package", id, ct))
            return Notice("You and the supplier must both sign every activity agreement before publishing.", id);
        if (!await PriceCovers(id, package.PriceMinor, ct)) return Notice(LowPrice, id);
        if (!await AgencyPackageAvailability.ActiveAgencies(db, DateTime.UtcNow).AnyAsync(row => row.AccountId == actor.AccountId, ct))
            return Notice("Publishing requires an active agency subscription.", id);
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
        var request = await db.CoordinationRequests.AsNoTracking().Include(row => row.Agency).Include(row => row.Supplier).Include(row => row.Place).Include(row => row.AgencyPackage)
            .SingleOrDefaultAsync(row => row.RequestId == id && (row.AgencyId == actor.AccountId || row.SupplierId == actor.AccountId), ct);
        if (request is null) return NotFound();
        var allowed = ConversationAccess.For(db, actor.AccountId, actor.RoleCode);
        var conversation = await Membership(id, actor.AccountId).Where(key => allowed.Any(member => member.ConversationId == key))
            .Select(key => (Guid?)key).SingleOrDefaultAsync(ct);
        var messages = conversation is Guid threadId ? await ConversationAccess.ReadAsync(db, actor.AccountId, threadId, ct) : [];
        ViewData["Signers"] = await db.AgreementSignatures.Where(row => row.AgreementKind == "activity" && row.AgreementId == id).Select(row => row.SignerId).ToListAsync(ct);
        if (request.PerPerson)
            ViewData["Booked"] = await db.Bookings.Where(row => row.PackageId == request.PackageId && row.Status == "Confirmed").SumAsync(row => (int)row.PartySize, ct);
        // An accepted cooking request of the same day, time and group can be part of the supplier's price.
        if (request.SupplierId == actor.AccountId && !request.PerPerson)
            ViewData["HostedServices"] = (await db.HostingRequests.AsNoTracking().Where(row => row.SupplierId == actor.AccountId && row.Status == "Accepted" && row.ServiceId != null && row.PartySize == request.GroupSize).ToListAsync(ct))
                .Where(row => TimeZoneInfo.ConvertTimeFromUtc(row.StartsUtc, HostingService.JordanTime) == request.ActivityLocalTime).ToList();
        return View(new ActivityThread(request, request.AgencyId == actor.AccountId, messages));
    }

    [HttpPost("activity/{id:guid}/messages")]
    public async Task<IActionResult> ActivityMessage(Guid id, string? body, CancellationToken ct)
    {
        var actor = await Actor(ct);
        if (actor is null) return Forbid();
        var allowed = ConversationAccess.For(db, actor.AccountId, actor.RoleCode);
        var conversation = await Membership(id, actor.AccountId)
            .Where(key => allowed.Any(member => member.ConversationId == key))
            .Select(key => (Guid?)key).SingleOrDefaultAsync(ct);
        if (conversation is null)
        {
            var request = await db.CoordinationRequests.AsNoTracking().SingleOrDefaultAsync(row => row.RequestId == id &&
                (row.AgencyId == actor.AccountId || row.SupplierId == actor.AccountId), ct);
            if (request is null || await db.Conversations.AnyAsync(row => row.RequestId == id, ct)) return NotFound();
            if (!Valid(body,2000)) { TempData["HostingError"] = "Enter a message of up to 2,000 characters."; return RedirectToAction(nameof(Activity), new { id }); }
            // An included service starts without a chat; the first message opens it.
            var thread = new Conversation { ConversationId = Guid.NewGuid(), ConversationKind = "Coordination", RequestId = id,
                ConversationParticipants = [new() { AccountId = request.AgencyId }, new() { AccountId = request.SupplierId }] };
            db.Conversations.Add(thread);
            await db.SaveChangesAsync(ct);
            conversation = thread.ConversationId;
        }
        if (Valid(body,2000))
        {
            await ConversationAccess.SendAsync(db, conversation.Value, actor.AccountId, body!.Trim(), ct);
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
        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        // Until both sides sign, the agency can still take the activity out; otherwise a missing signature would block the package.
        var changed = await db.CoordinationRequests.Where(row => row.RequestId == requestId && row.PackageId == id &&
            row.AgencyId == actor.AccountId && row.AgencyPackage.Status == "Draft" && row.Status != "Cancelled" &&
            db.AgreementSignatures.Count(sign => sign.AgreementKind == "activity" && sign.AgreementId == row.RequestId &&
                (sign.SignerId == row.AgencyId || sign.SignerId == row.SupplierId)) < 2)
            .ExecuteUpdateAsync(set => set.SetProperty(row => row.Status, "Cancelled").SetProperty(row => row.AttachedDayNumber, (short?)null), ct);
        await transaction.CommitAsync(ct);
        return Notice(changed == 1 ? "Activity removed from this draft." : "An activity signed by both sides cannot be removed.", id);
    }

    /// <summary>The activities of this package whose agreement carries the signatures of the agency and the supplier.</summary>
    private async Task<HashSet<Guid>> SignedByBoth(Guid package, CancellationToken ct) =>
        (await db.CoordinationRequests.Where(row => row.PackageId == package &&
            db.AgreementSignatures.Count(sign => sign.AgreementKind == "activity" && sign.AgreementId == row.RequestId &&
                (sign.SignerId == row.AgencyId || sign.SignerId == row.SupplierId)) == 2)
            .Select(row => row.RequestId).ToListAsync(ct)).ToHashSet();

    [Authorize(Roles = "Agency")]
    [HttpPost("{id:guid}/presentation")]
    [RequestSizeLimit(PhotoStore.MaxOfferRequest)]
    public async Task<IActionResult> Presentation(Guid id, IFormFile? image, IFormFile? video, bool removeImage, bool removeVideo, CancellationToken ct)
    {
        var actor = await Actor(ct);
        if (actor is null) return Forbid();
        if (!await db.AgencyPackages.AnyAsync(row => row.PackageId == id && row.AgencyId == actor.AccountId && (row.Status == "Draft" || row.Status == "Published"), ct)) return NotFound();
        var newImage = image is null ? null : await photos.SaveOfferAsync(image, ct, video: false);
        var newVideo = video is null ? null : await photos.SaveOfferAsync(video, ct);
        if ((image is not null && newImage is null) || (video is not null && (newVideo is null || !PhotoStore.IsVideo(newVideo))))
        {
            photos.DeleteOffer(newImage);
            photos.DeleteOffer(newVideo);
            return Notice("Choose a JPG, PNG or WebP photo under 5 MB, or an MP4 or WebM video under 20 MB.", id);
        }
        var replaced = new List<string>();
        var media = await db.OfferMedia.Where(row => row.PackageId == id && (row.SortOrder == 0 || row.SortOrder == 1)).ToListAsync(ct);
        foreach (var (kind, address, remove, slot) in new[] { ("Image", newImage, removeImage, (short)0), ("Video", newVideo, removeVideo, (short)1) })
        {
            var existing = media.SingleOrDefault(row => row.SortOrder == slot);
            if (address is null && !remove) continue;
            if (existing is not null) replaced.Add(existing.StorageKey);
            if (address is null)
            {
                if (existing is not null) db.Remove(existing);
                continue;
            }
            if (existing is null) db.Add(existing = new OfferMedium { PackageId = id, SortOrder = slot });
            existing.MediaKind = kind;
            existing.StorageKey = address;
        }
        await db.SaveChangesAsync(ct);
        foreach (var address in replaced) photos.DeleteOffer(address);
        return Notice("Photos saved.", id);
    }

    [AllowAnonymous]
    [HttpGet("/jordan/packages")]
    [HttpGet("/jordan/offers")]
    public async Task<IActionResult> Public(string? destination, string? origin, byte? category, Guid? package, string? kind,
        string? chapter, [FromServices] SupplierCatalogService services, CancellationToken ct)
    {
        // One catalog page: the older packages address opens it on the packages tab.
        if (Request.Path.StartsWithSegments("/jordan/packages"))
            return LocalRedirect(Microsoft.AspNetCore.WebUtilities.QueryHelpers.AddQueryString("/jordan/offers",
                Request.Query.Where(row => row.Key != "kind").Append(new("kind", "packages"))));
        if (kind is not ("services" or "packages"))
            kind = kind is null && string.IsNullOrWhiteSpace(chapter + destination + origin) && category is null && package is null ? "services" : null;
        var catalog = AgencyPackageAvailability.Published(db, DateTime.UtcNow).AsNoTracking();
        // An offer belongs to an area through its place: the ruins of Jerash count as Jerash, and a longer package counts for every area it visits.
        var area = JordanStops.FindArea(chapter);
        ViewData["Area"] = area;
        var areaPlaces = area is null ? [] : (await db.Places.AsNoTracking().Select(row => new { row.PlaceId, row.EnglishName, row.Governorate }).ToListAsync(ct))
            .Where(row => JordanStops.AreaOf(row.EnglishName, row.Governorate) == area).Select(row => row.PlaceId).ToArray();
        if (area is not null)
            catalog = catalog.Where(row => areaPlaces.Contains(row.PlaceId) ||
                db.PackageDays.Any(day => day.PackageId == row.PackageId && day.DestinationId != null && areaPlaces.Contains(day.DestinationId.Value)));
        var search = destination?.Trim();
        if (search?.EndsWith(", Jordan", StringComparison.OrdinalIgnoreCase) == true)
            search = search[..^8].TrimEnd();
        search = search is { Length: > 0 and <= 120 } ? SearchText.Normalize(search) : null;
        if (search is not null)
        {
            var texts = await catalog.Select(row => new { row.PackageId, row.Title, row.TitleArabic, Place = row.Place.EnglishName, row.Place.ArabicName, row.Agency.BusinessName }).ToListAsync(ct);
            var found = texts.Where(row => SearchText.Normalize($"{row.Title} {row.TitleArabic} {row.Place} {row.ArabicName} {row.BusinessName}").Contains(search, StringComparison.Ordinal))
                .Select(row => row.PackageId).ToArray();
            catalog = catalog.Where(row => found.Contains(row.PackageId));
        }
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
        ViewData["Kind"] = kind;
        // An agency looking at its own package sees that card alone, with the way back to it.
        if (package is Guid mine && User.IsInRole("Agency") && (await users.GetUserAsync(User))?.AccountId is Guid owner &&
            await db.AgencyPackages.AnyAsync(row => row.PackageId == mine && row.AgencyId == owner, ct))
            ViewData["Preview"] = mine;
        var traveler = User.IsInRole("Traveler") ? (await users.GetUserAsync(User))?.AccountId : null;
        var seats = new Dictionary<Guid, SeatAvailability.Seats>();
        if (kind != "packages")
        {
            var branchIds = category is null ? null : await db.ServiceBranches.Where(row => row.CategoryId == category)
                .Select(row => row.BranchId).ToListAsync(ct);
            var list = (await services.PublicAsync(ct))
                .Where(item => area is null || areaPlaces.Contains(item.PlaceId))
                .Where(item => branchIds == null || branchIds.Contains(item.BranchId))
                .Where(item => search is null ||
                    SearchText.Normalize($"{item.Title} {item.TitleArabic} {item.Place} {item.ArabicPlace} {item.Supplier}").Contains(search, StringComparison.Ordinal))
                .ToList();
            foreach (var (id, row) in await SeatAvailability.Services(db, list.Select(item => item.Id).ToArray(), traveler, ct)) seats[id] = row;
            ViewData["Services"] = list.OrderBy(item => seats.GetValueOrDefault(item.Id)?.Full == true).ToList();
        }
        if (kind == "services")
            catalog = catalog.Where(_ => false);
        ViewData["Categories"] = await db.Categories.AsNoTracking().OrderBy(row => row.CategoryId).ToListAsync(ct);
        var packages = await PublishedPackageCatalog.LoadAsync(db, catalog, ct);
        foreach (var (id, row) in await SeatAvailability.Packages(db, packages.Select(item => item.Id).ToArray(), traveler, ct)) seats[id] = row;
        ViewData["Seats"] = seats;
        // What can still be booked comes first; a full offer stays visible after it.
        return View(packages.OrderBy(item => seats.GetValueOrDefault(item.Id)?.Full == true).ToList());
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

    private IActionResult Notice(string message, Guid? id = null, string page = nameof(Packages))
    {
        TempData["HostingNotice"] = message;
        return id is null ? RedirectToAction(page) : RedirectToAction(nameof(Edit), new { id });
    }

    private static bool Valid(string? text, int limit) => text?.Trim() is { Length: > 0 } value && value.Length <= limit;
    /// <summary>A text over its limit is refused by the checks, so it is not sent for translation.</summary>
    private static string? Within(string? text, int limit) => Valid(text, limit) ? text : null;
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
