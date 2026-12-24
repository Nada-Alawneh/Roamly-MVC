using Microsoft.AspNetCore.RateLimiting;
using Roamly.Web.Services.AI;
using System.Data;
using System.Text.Json;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Roamly.Web.Data;
using Roamly.Web.Data.Entities;
using Roamly.Web.DTOs;
using Roamly.Web.Services.Agreements;
using Roamly.Web.Services.Catalog;
using Roamly.Web.Services.Hosting;
using Roamly.Web.Services.Payments;

namespace Roamly.Web.Controllers;

[AutoValidateAntiforgeryToken]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
[Route("jordan")]
public sealed class TravelerJourneyController(RoamlyDbContext db, UserManager<RoamlyIdentityUser> users,
    SupplierCatalogService catalog, TravelerAiPlanner ai, PaymentEnvironment payments) : Controller
{
    private const string PlanKey = "SavePlan";
    private const string ReserveKey = "Reservation";
    private static readonly TimeSpan DraftLifetime = TimeSpan.FromHours(24);
    private const string SignInUrl = "/travelerDashboard/sign-in.html?next=";

    public sealed record PlanInput(string? Origin, string? Arrival, int PlaceId, DateOnly Start, DateOnly End,
        short Travelers, decimal? Budget, string? Style, short[]? Interests, string[]? Days, string? Language = null, bool Generated = false);
    public sealed record ArrivalAirport(string Code, string EnglishName, string ArabicName);
    public static IReadOnlyList<ArrivalAirport> ArrivalAirports { get; } =
    [
        new("AMM", "Queen Alia International Airport", "مطار الملكة علياء الدولي"),
        new("ADJ", "Amman City Airport (Marka)", "مطار مدينة عمّان (ماركا)"),
        new("AQJ", "King Hussein International Airport – Aqaba", "مطار الملك الحسين الدولي – العقبة")
    ];

    public static ArrivalAirport? FindArrivalAirport(string? value) => ArrivalAirports.FirstOrDefault(airport =>
        string.Equals(airport.Code, value?.Trim(), StringComparison.OrdinalIgnoreCase) ||
        string.Equals(airport.EnglishName, value?.Trim(), StringComparison.OrdinalIgnoreCase) ||
        string.Equals(airport.ArabicName, value?.Trim(), StringComparison.Ordinal));

    public sealed record PlanPage(PlanInput? Draft, List<Place> Places, List<Category> Categories, OfferCards Offers);
    public sealed record OfferCards(IReadOnlyList<SupplierCatalogService.CatalogItem> Services, IReadOnlyList<PublishedPackageCatalog.PublicPackage> Packages,
        IReadOnlyDictionary<Guid, PlanOfferSelection> OfferSelections);
    public sealed record SavedPlanPage(TripPlan Plan, OfferCards Offers, bool ConfirmRemoval);
    public sealed record Selection(string Kind, Guid Id, DateOnly Date, short Party, long? ReviewedTotal, string? ReturnTo = null);
    public sealed record Listing(string Title, string Details, Guid Partner, string Currency, byte Digits,
        long Price, short Capacity, DateOnly? FixedDate, bool PerPerson, string? TitleArabic = null, string? DetailsArabic = null,
        short? FixedPartySize = null);
    public sealed record Review(Selection Selection, Listing Listing);
    private sealed record ReservationDraft(Selection Selection, Listing Listing);
    public sealed record TripPage(List<TripPlan> Plans, List<Booking> Bookings, IReadOnlyDictionary<Guid, HashSet<Guid>> Signatures);
    private static DateOnly Today => DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, HostingService.JordanTime));

    [HttpGet("journey")]
    public IActionResult Journey() => View();

    [HttpGet("plan")]
    public async Task<IActionResult> Plan(bool result, CancellationToken ct)
    {
        var draft = await Read<PlanInput>(PlanKey, ct);
        if (!result && draft is not null) draft = draft with { Days = null };
        var offers = draft?.Days is { Length: > 0 } ? await ai.Matches(draft.PlaceId, draft.Origin!, draft.Start, draft.End,
            draft.Travelers, draft.Budget, draft.Interests, ct) : [];
        return await ShowPlan(draft, offers, ct);
    }

    private async Task<IActionResult> ShowPlan(PlanInput? draft, List<TravelerAiPlanner.Offer> offers, CancellationToken ct)
    {
        var places = await NarrativePlaceOptions.Load(db, ct, draft is null ? [] : [draft.PlaceId]);
        return View("Plan", new PlanPage(draft, places,
            await db.Categories.AsNoTracking().OrderBy(row => row.EnglishName).ToListAsync(ct),
            await LoadOfferCards(offers, draft?.Travelers ?? 1, "/jordan/plan?result=true#matching-offers", ct)));
    }

    private async Task<OfferCards> LoadOfferCards(List<TravelerAiPlanner.Offer> offers, short travelers, string returnTo, CancellationToken ct)
    {
        var serviceIds = offers.Where(offer => offer.Kind == "service").Select(offer => offer.Id).ToArray();
        var packageIds = offers.Where(offer => offer.Kind == "package").Select(offer => offer.Id).ToArray();
        var services = serviceIds.Length == 0 ? [] : await catalog.PublicAsync(ct, serviceIds);
        var packages = packageIds.Length == 0 ? [] : await PublishedPackageCatalog.LoadAsync(db,
            AgencyPackageAvailability.Published(db, DateTime.UtcNow).Where(row => packageIds.Contains(row.PackageId)), ct);
        var selections = offers.ToDictionary(offer => offer.Id, offer =>
            new PlanOfferSelection(offer.Kind, offer.Id, offer.Date, travelers, offer.Total, offer.Currency, returnTo));
        return new OfferCards(
            services.OrderBy(item => Array.IndexOf(serviceIds, item.Id)).ToList(),
            packages.OrderBy(item => Array.IndexOf(packageIds, item.Id)).ToList(), selections);
    }

    [HttpPost("plan")]
    public Task<IActionResult> Plan(PlanInput input, string intent, CancellationToken ct) =>
        PreparePlan(input, intent == "save" ? "save" : "preview", ct);

    [HttpPost("plan/generate")]
    [EnableRateLimiting("roamly-ai")]
    public Task<IActionResult> GeneratePlan(PlanInput input, CancellationToken ct) => PreparePlan(input, "ai", ct);

    private async Task<IActionResult> PreparePlan(PlanInput input, string intent, CancellationToken ct)
    {
        if (input.Origin == "Inbound")
        {
            var airport = FindArrivalAirport(input.Arrival);
            if (airport is null) return Error("Plan", "Choose a Jordanian arrival airport.");
            input = input with { Arrival = airport.Code };
        }
        else
        {
            input = input with { Arrival = input.Arrival?.Trim() };
        }

        var place = await db.Places.FirstOrDefaultAsync(row => row.PlaceId == input.PlaceId && row.IsActive, ct);
        var ids = (input.Interests ?? []).Distinct().ToArray();
        var interests = await db.Categories.Where(row => ids.Contains(row.CategoryId)).ToListAsync(ct);
        var length = input.End.DayNumber - input.Start.DayNumber + 1;
        if (!ModelState.IsValid || place is null || input.Origin is not ("Local" or "Inbound") ||
            string.IsNullOrWhiteSpace(input.Arrival) || input.Arrival.Length > 200 || input.Start < Today ||
            length is < 1 or > 30 || input.Travelers is < 1 or > 100 || input.Budget is < 0 or > 100000 ||
            input.Style is not ("Relaxed" or "Balanced" or "Active") || ids.Length != interests.Count)
            return Error("Plan", "Check your dates, destination and trip details.");

        var arabic = input.Language == "ar";
        var options = string.Join(arabic ? "، " : ", ", interests.Select(row => arabic ? row.ArabicName : row.EnglishName));
        var days = intent == "save" ? input.Days ?? [] : Enumerable.Range(1, length)
            .Select(day => arabic
                ? (day == 1 ? $"الوصول إلى {place.ArabicName} والتعرّف على المنطقة." : $"تجوّل في {place.ArabicName} على راحتك. {options}".Trim())
                : (day == 1 ? $"Arrive at {place.EnglishName} and explore nearby." :
                    $"Explore {place.EnglishName} at your own pace. {options}".Trim())).ToArray();
        var generated = false;
        List<TravelerAiPlanner.Offer>? matchedOffers = null;
        if (intent == "ai")
        {
            if (User.Identity?.IsAuthenticated == true && !User.IsInRole("Traveler")) return Forbid();
            matchedOffers = await ai.Matches(place.PlaceId, input.Origin!, input.Start, input.End, input.Travelers, input.Budget, ids, ct);
            var localStart = input.Origin == "Local" ? await db.Places.AsNoTracking()
                .Where(row => row.IsActive && (row.EnglishName == input.Arrival || row.ArabicName == input.Arrival))
                .Select(row => arabic ? row.ArabicName : row.EnglishName).FirstOrDefaultAsync(ct) : null;
            var arrivalLabel = input.Origin == "Inbound" && FindArrivalAirport(input.Arrival) is { } airport
                ? (arabic ? airport.ArabicName : airport.EnglishName) : localStart ?? input.Arrival!;
            var result = await ai.Draft(place, input.Origin!, arrivalLabel, input.Start, input.End, input.Travelers,
                input.Budget, input.Style!, interests.Select(row => input.Language == "ar" ? row.ArabicName : row.EnglishName).ToArray(),
                input.Language == "ar" ? "ar" : "en", matchedOffers, ct);
            if (result is not null)
            {
                days = result;
                generated = true;
            }
            else
            {
                ViewData["PlanUsedBasicDraft"] = true;
                days[0] = arabic
                    ? $"ابدأ من {arrivalLabel} وتوجّه إلى {place.ArabicName}. خذ وقتك لتتعرّف على المنطقة."
                    : $"Start from {arrivalLabel} and head to {place.EnglishName}. Take time to get to know the area.";
            }
        }
        if (days.Length != length || days.Any(day => string.IsNullOrWhiteSpace(day) || day.Length > 1000))
            return Error("Plan", "Include a short plan for every day.");
        var previous = intent == "save" ? await Read<PlanInput>(PlanKey, ct) : null;
        input = input with { Days = days, Interests = ids, Generated = generated || previous?.Generated == true };
        await Write(PlanKey, PlanKey, input, ct);
        if (matchedOffers is not null) return await ShowPlan(input, matchedOffers, ct);
        if (intent != "save") return RedirectToAction(nameof(Plan), new { result = true });
        var traveler = await Traveler(ct);
        if (traveler is null) return User.Identity?.IsAuthenticated == true ? Forbid() : Redirect(SignInUrl + "jordan-plan");

        await using var saveTransaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        var lockName = $"roamly-traveler-credit:{traveler.Value:N}";
        await db.Database.ExecuteSqlInterpolatedAsync($"""
            DECLARE @result int;
            EXEC @result=sp_getapplock @Resource={lockName}, @LockMode='Exclusive', @LockOwner='Transaction', @LockTimeout=5000;
            IF @result < 0 THROW 51076, 'Traveler billing is busy.', 1;
            """, ct);
        var account = await db.Accounts.SingleAsync(row => row.AccountId == traveler.Value, ct);
        var now = DateTime.UtcNow;
        if (account.FreePlanUsedUtc is null)
            account.FreePlanUsedUtc = now;
        else if (!await db.PlanPurchases.AnyAsync(row => row.AccountId == traveler.Value && row.Status == "Paid" &&
                     row.ChargeKind == "Subscription" && row.StartsUtc <= now && row.EndsUtc > now, ct))
        {
            var credit = await db.PlanPurchases.Where(row => row.AccountId == traveler.Value && row.Status == "Paid"
                && row.ChargeKind == "TripCredit" && row.CreditsRemaining > 0).OrderBy(row => row.PaidUtc).FirstOrDefaultAsync(ct);
            if (credit is null)
            {
                if (!payments.IsSimulation(HttpContext))
                {
                    TempData["HostingError"] = "Your free plan has already been saved. Plan purchases are currently unavailable. Your draft is still here.";
                    return RedirectToAction(nameof(Plan), new { result = true });
                }
                TempData["HostingNotice"] = "Choose a traveler plan to save another itinerary. Your draft is still here.";
                return LocalRedirect("/travelerDashboard/pricing.html#traveler-plans");
            }
            credit.CreditsRemaining--;
        }

        var trip = new TripPlan
        {
            TravelerId = traveler.Value, Origin = input.Origin, ArrivalDetails = input.Origin == "Inbound" ? FindArrivalAirport(input.Arrival)?.EnglishName : input.Arrival, Preferences = input.Style,
            Title = place.EnglishName + " itinerary", StartDate = input.Start, EndDate = input.End, Travelers = input.Travelers,
            CurrencyCode = "JOD", BudgetMinor = (long?)(input.Budget * 1000), Categories = interests,
            TripPlanStops = [new TripPlanStop { StopNumber = 1, PlaceId = place.PlaceId, StartDate = input.Start, EndDate = input.End }],
            TripPlanDays = days.Select((day, index) => new TripPlanDay { DayNumber = (short)(index + 1), Title = $"Day {index + 1}", Details = day }).ToList()
        };
        db.TripPlans.Add(trip);
        await db.SaveChangesAsync(ct);
        await saveTransaction.CommitAsync(ct);
        Clear(PlanKey);
        return RedirectToAction(nameof(Trips));
    }

    [HttpGet("reserve/{kind}/{id:guid}")]
    public async Task<IActionResult> Reserve(string kind, Guid id, DateOnly? date, short? party, string? returnTo, CancellationToken ct)
    {
        var listing = await Find(kind, id, ct);
        if (listing is null) return NotFound();
        var selectedDate = listing.FixedDate ?? (date is DateOnly requested && requested >= Today ? requested : Today);
        var selectedParty = listing.FixedPartySize ?? (party is > 0 && party <= listing.Capacity ? party.Value : (short)1);
        return View(new Review(new Selection(kind, id, selectedDate, selectedParty, null, OfferReturnPath(returnTo)), listing));
    }

    private string? OfferReturnPath(string? path)
    {
        if (path is not { Length: > 0 and <= 1200 } || !Url.IsLocalUrl(path)) return null;
        var route = path.Split('?', '#')[0];
        return route is "/jordan/plan" or "/jordan/offers" or "/jordan/packages" or "/experiences/local" ||
            (route.StartsWith("/jordan/my-trips/", StringComparison.Ordinal) &&
                Guid.TryParse(route["/jordan/my-trips/".Length..], out _)) ? path : null;
    }

    [HttpGet("reserve/resume")]
    public async Task<IActionResult> Resume(CancellationToken ct)
    {
        var draft = await Read<ReservationDraft>(ReserveKey, ct);
        if (draft is null) return RedirectToAction(nameof(Journey));
        var selection = draft.Selection;
        var listing = await Find(selection.Kind, selection.Id, ct);
        if (listing is null) return Error("Journey", "This listing is no longer available.");
        if (listing != draft.Listing)
            return Error("Reserve", "The price or arrangements changed. Review the listing again.",
                new { selection.Kind, selection.Id, date = selection.Date.ToString("yyyy-MM-dd"), selection.Party, selection.ReturnTo });
        return View("Reserve", new Review(selection, listing));
    }

    [HttpPost("reserve")]
    public async Task<IActionResult> Reserve(Selection selection, CancellationToken ct)
    {
        selection = selection with { ReturnTo = OfferReturnPath(selection.ReturnTo) };
        var listing = await Find(selection.Kind, selection.Id, ct);
        if (listing is null) return Error("Journey", "This listing is no longer available.");
        var total = listing.PerPerson ? listing.Price * selection.Party : listing.Price;
        if (!ModelState.IsValid || selection.Party < 1 || selection.Party > listing.Capacity ||
            (listing.FixedPartySize is short group && selection.Party != group) ||
            selection.Date < Today || (listing.FixedDate is DateOnly day && day != selection.Date))
            return Error("Reserve", "Choose an available date and group size.", new { selection.Kind, selection.Id, selection.ReturnTo });

        if (selection.ReviewedTotal is null)
        {
            if (await ActiveReservations(selection, DateTime.UtcNow).SumAsync(row => (int)row.PartySize, ct) + selection.Party > listing.Capacity)
                return Error("Reserve", "There are not enough places left for your group.",
                    new { selection.Kind, selection.Id, date = selection.Date.ToString("yyyy-MM-dd"), selection.Party, selection.ReturnTo });
            await Write(ReserveKey, selection.Kind == "package" ? "BookPackage" : "BookService",
                new ReservationDraft(selection with { ReviewedTotal = total }, listing), ct);
            return RedirectToAction(nameof(Resume));
        }

        var reviewed = await Read<ReservationDraft>(ReserveKey, ct);
        if (reviewed?.Selection != selection || reviewed.Listing != listing || selection.ReviewedTotal != total)
            return Error("Reserve", "The price or arrangements changed. Review the listing again.",
                new { selection.Kind, selection.Id, date = selection.Date.ToString("yyyy-MM-dd"), selection.Party, selection.ReturnTo });
        var traveler = await Traveler(ct);
        if (traveler is null) return User.Identity?.IsAuthenticated == true ? Forbid() : Redirect(SignInUrl + "resume-reservation");

        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        var key = $"roamly-{selection.Kind}:{selection.Id}";
        await db.Database.ExecuteSqlInterpolatedAsync($"""
            DECLARE @result int;
            EXEC @result = sp_getapplock @Resource = {key}, @LockMode = 'Exclusive', @LockOwner = 'Transaction', @LockTimeout = 5000;
            IF @result < 0 THROW 51070, 'Reservation is busy.', 1;
            """, ct);
        var current = await Find(selection.Kind, selection.Id, ct);
        if (current != listing) return Error("Resume", "Availability or details changed. Review the listing again.");
        var now = DateTime.UtcNow;
        var inventory = ActiveReservations(selection, now);
        var existing = await inventory.FirstOrDefaultAsync(row => row.TravelerId == traveler && row.CustomOfferId == null &&
            row.PartySize == selection.Party && row.ServiceDate == selection.Date && row.GrossMinor == total, ct);
        if (existing is not null) return RedirectToAction(nameof(Trips));
        if (await inventory.SumAsync(row => (int)row.PartySize, ct) + selection.Party > listing.Capacity)
            return Error("Resume", "There are not enough places left for your group.");
        var requiresPayment = payments.IsSimulation(HttpContext) || payments.IsJoPaccSandbox(HttpContext);
        var booking = new Booking
        {
            BookingId = Guid.NewGuid(),
            PartnerId = listing.Partner, TravelerId = traveler.Value, OfferTitle = listing.Title, CurrencyCode = listing.Currency,
            PackageId = selection.Kind == "package" ? selection.Id : null, ServiceId = selection.Kind == "service" ? selection.Id : null,
            ServiceDate = selection.Date, PartySize = selection.Party, GrossMinor = total, PaymentMode = requiresPayment ? "Full" : "None",
            Status = requiresPayment ? "PendingPayment" : "Confirmed",
            PaymentExpiresUtc = requiresPayment ? now.AddMinutes(selection.Kind == "service" ? 1440 : 30) : null, ConfirmedUtc = requiresPayment ? null : now,
            TermsSnapshotJson = JsonSerializer.Serialize(new { listing.Details, listing.DetailsArabic, selection.Date, selection.Party, Total = total })
        };
        db.Bookings.Add(booking);
        if (ServiceBookingSignatures.Required(booking))
            ServiceBookingSignatures.Notify(db, listing.Partner, booking.BookingId, "requested",
                "A service booking is waiting for your signature.", $"/agreements/booking/{booking.BookingId}");
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
        Clear(ReserveKey);
        TempData["HostingNotice"] = !requiresPayment ? "Booking confirmed. No payment was collected." :
            ServiceBookingSignatures.Required(booking) ? "Review and sign the agreement before payment." : null;
        return RedirectToAction(nameof(Trips));
    }

    private IQueryable<Booking> ActiveReservations(Selection selection, DateTime now) =>
        db.Bookings.Where(row => (selection.Kind == "package" ? row.PackageId == selection.Id :
            row.ServiceId == selection.Id && row.ServiceDate == selection.Date) &&
            (row.Status == "Confirmed" || (row.Status == "PendingPayment" && row.PaymentExpiresUtc > now)));

    [HttpGet("my-trips")]
    public async Task<IActionResult> Trips(CancellationToken ct)
    {
        var traveler = await Traveler(ct);
        if (traveler is null) return Challenge();
        var bookings = await db.Bookings.AsNoTracking().Include(row => row.CurrencyCodeNavigation)
            .Where(row => row.TravelerId == traveler).OrderByDescending(row => row.CreatedUtc).ToListAsync(ct);
        var ids = bookings.Where(ServiceBookingSignatures.Required).Select(row => row.BookingId).ToArray();
        var signed = await db.AgreementSignatures.AsNoTracking()
            .Where(row => row.AgreementKind == "booking" && ids.Contains(row.AgreementId))
            .Select(row => new { row.AgreementId, row.SignerId }).ToListAsync(ct);
        await this.ShowArabicTitles(db, bookings.Select(row => row.BookingId), ct);
        return View(new TripPage(
            await db.TripPlans.AsNoTracking().Include(row => row.TripPlanStops).ThenInclude(row => row.Place)
                .Where(row => row.TravelerId == traveler).OrderByDescending(row => row.SavedUtc).ToListAsync(ct),
            bookings, signed.GroupBy(row => row.AgreementId).ToDictionary(group => group.Key, group => group.Select(row => row.SignerId).ToHashSet())));
    }

    [HttpGet("my-trips/{id:guid}")]
    public async Task<IActionResult> SavedPlan(Guid id, bool remove, CancellationToken ct)
    {
        var traveler = await Traveler(ct);
        if (traveler is null) return Challenge();
        var plan = await db.TripPlans.AsNoTracking().AsSplitQuery()
            .Include(row => row.TripPlanDays).Include(row => row.TripPlanStops).ThenInclude(row => row.Place)
            .Include(row => row.Categories).Include(row => row.CurrencyCodeNavigation)
            .SingleOrDefaultAsync(row => row.TripPlanId == id && row.TravelerId == traveler, ct);
        if (plan is null) return NotFound();

        List<TravelerAiPlanner.Offer> matches = [];
        if (!remove && plan.EndDate >= Today)
        {
            var interests = plan.Categories.Select(category => (short)category.CategoryId).ToArray();
            var budget = plan.CurrencyCode == "JOD" ? plan.BudgetMinor / 1000m : null;
            foreach (var stop in plan.TripPlanStops.OrderBy(stop => stop.StopNumber))
            {
                if ((stop.StartDate ?? plan.StartDate) is not DateOnly start || (stop.EndDate ?? plan.EndDate) is not DateOnly end) continue;
                if (start < Today) start = Today;
                if (end < start || end.DayNumber - start.DayNumber >= 30) continue;
                matches.AddRange(await ai.Matches(stop.PlaceId, plan.Origin, start, end, plan.Travelers, budget, interests, ct));
            }
        }
        var cards = await LoadOfferCards(matches.DistinctBy(offer => offer.Id).ToList(), plan.Travelers,
            $"/jordan/my-trips/{id}#matching-offers", ct);
        return View(new SavedPlanPage(plan, cards, remove));
    }

    [HttpPost("my-trips/{id:guid}/remove")]
    public async Task<IActionResult> RemoveSavedPlan(Guid id, CancellationToken ct)
    {
        var traveler = await Traveler(ct);
        if (traveler is null) return Challenge();
        var plan = await db.TripPlans.AsSplitQuery().Include(row => row.TripPlanDays)
            .Include(row => row.TripPlanStops).Include(row => row.TripPlanShares).Include(row => row.Categories)
            .SingleOrDefaultAsync(row => row.TripPlanId == id && row.TravelerId == traveler, ct);
        if (plan is null) return NotFound();

        db.TripPlanDays.RemoveRange(plan.TripPlanDays);
        db.TripPlanStops.RemoveRange(plan.TripPlanStops);
        db.TripPlanShares.RemoveRange(plan.TripPlanShares);
        plan.Categories.Clear();
        db.TripPlans.Remove(plan);
        await db.SaveChangesAsync(ct);
        TempData["HostingNotice"] = "Itinerary removed from My Trips.";
        return RedirectToAction(nameof(Trips));
    }

    private async Task<Listing?> Find(string kind, Guid id, CancellationToken ct)
    {
        if (kind == "package")
        {
            var package = await AgencyPackageAvailability.Published(db, DateTime.UtcNow).AsNoTracking().Include(row => row.CurrencyCodeNavigation)
                .Include(row => row.PackageDays).SingleOrDefaultAsync(row => row.PackageId == id, ct);
            if (package is null) return null;
            var details = string.Join("\n", new[] { package.Description, $"Pickup: {package.MeetingPoint}", $"Drop-off: {package.EndPoint}",
                $"Through {package.EndDate:yyyy-MM-dd}" }.Concat(package.PackageDays.OrderBy(day => day.DayNumber)
                .Select(day => $"Day {day.DayNumber}: {day.Title}\n{day.Details}\n{day.TransportDetails}\n{day.HotelName}")));
            const string pendingArabic = "التفاصيل العربية قيد الإعداد.";
            var detailsArabic = string.Join("\n", new[] { package.DescriptionArabic ?? pendingArabic,
                $"الانطلاق: {package.PickupArabic ?? "تُراجع مع المكتب"}", $"الوصول: {package.DropoffArabic ?? "تُراجع مع المكتب"}",
                $"حتى {package.EndDate:yyyy-MM-dd}" }.Concat(package.PackageDays.OrderBy(day => day.DayNumber)
                .Select(day => $"اليوم {day.DayNumber}: {day.TitleArabic ?? "برنامج اليوم"}\n{day.DetailsArabic ?? pendingArabic}\n{day.TransportArabic}\n{day.HotelName}")));
            var groupSize = await db.CoordinationRequests.Where(row => row.PackageId == id && row.Status == "Confirmed")
                .Select(row => (short?)row.GroupSize).FirstOrDefaultAsync(ct);
            return new Listing(package.Title, details, package.AgencyId, package.CurrencyCode, package.CurrencyCodeNavigation.MinorUnitDigits,
                package.PriceMinor, package.Capacity!.Value, package.StartDate, true, package.TitleArabic, detailsArabic, groupSize);
        }
        if (kind != "service") return null;
        var item = (await catalog.PublicAsync(ct)).SingleOrDefault(row => row.Id == id);
        if (item?.Capacity is not short capacity || item.PriceMinor <= 0) return null;
        var partner = await db.SupplierServices.Where(row => row.ServiceId == id).Select(row => row.SupplierId).SingleAsync(ct);
        var date = item.StartsUtc is DateTime start ? DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(start, HostingService.JordanTime)) : (DateOnly?)null;
        return new Listing(item.Title, item.Description, partner, item.Currency, item.Digits, item.PriceMinor, capacity, date,
            item.PricingUnit == "Person", item.TitleArabic, item.DescriptionArabic);
    }

    private async Task<Guid?> Traveler(CancellationToken ct)
    {
        if (!User.IsInRole("Traveler") || await users.GetUserAsync(User) is not { } user) return null;
        return await db.Accounts.AnyAsync(row => row.AccountId == user.AccountId && row.RoleCode == "Traveler" && !row.IsSuspended, ct) ? user.AccountId : null;
    }

    private IActionResult Error(string action, string message, object? route = null)
    {
        TempData["HostingError"] = message;
        return RedirectToAction(action, route);
    }

    private async Task<T?> Read<T>(string key, CancellationToken ct) where T : class
    {
        if (!Guid.TryParseExact(Request.Cookies[CookieName(key)], "N", out var id)) return null;
        var now = DateTime.UtcNow;
        var json = await db.TravelerContinuations.AsNoTracking()
            .Where(row => row.Id == id && row.TravelerId == null && row.ExpiresUtc > now &&
                (key == PlanKey ? row.Action == PlanKey : row.Action == "BookPackage" || row.Action == "BookService"))
            .Select(row => row.PayloadJson).SingleOrDefaultAsync(ct);
        return json is null ? null : JsonSerializer.Deserialize<T>(json);
    }

    private async Task Write<T>(string key, string action, T value, CancellationToken ct)
    {
        var now = DateTime.UtcNow;
        var draft = new TravelerContinuation
        {
            Id = Guid.NewGuid(), Action = action, PayloadJson = JsonSerializer.Serialize(value),
            CreatedUtc = now, ExpiresUtc = now.Add(DraftLifetime)
        };
        db.TravelerContinuations.Add(draft);
        await db.SaveChangesAsync(ct);
        Response.Cookies.Append(CookieName(key), draft.Id.ToString("N"), new CookieOptions
        {
            HttpOnly = true, Secure = Request.IsHttps, SameSite = SameSiteMode.Lax,
            IsEssential = true, MaxAge = DraftLifetime, Path = "/jordan"
        });
    }

    private void Clear(string key) => Response.Cookies.Delete(CookieName(key), new CookieOptions { Path = "/jordan" });
    private static string CookieName(string key) => $"Roamly.Traveler.{key}";
}
