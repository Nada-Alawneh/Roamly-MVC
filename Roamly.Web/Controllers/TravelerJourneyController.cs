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
using Roamly.Web.Services.Itineraries;
using Roamly.Web.Services.Payments;

namespace Roamly.Web.Controllers;

[AutoValidateAntiforgeryToken]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
[Route("jordan")]
public sealed class TravelerJourneyController(RoamlyDbContext db, UserManager<RoamlyIdentityUser> users,
    SupplierCatalogService catalog, TravelerAiPlanner ai, PaymentEnvironment payments, BookingAllocationService allocations) : Controller
{
    private const string PlanKey = "SavePlan";
    private const string ReserveKey = "Reservation";
    private static readonly TimeSpan DraftLifetime = TimeSpan.FromHours(24);
    private const string SignInUrl = "/sign-in?next=";

    public sealed record PlanInput(string? Origin, string? Arrival, int[]? PlaceIds, DateOnly Start, DateOnly End,
        short Travelers, decimal? Budget, string? Style, short[]? Interests, string[]? Days, string? Note = null,
        bool EasyWalking = false, bool AvoidWater = false, string? With = null, bool WithoutAi = false);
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

    // Everything the traveler entered, shown at the top of a plan.
    public sealed record TripSummary(string English, string Arabic, string? Image, string? FromEnglish, string? FromArabic, DateOnly? Start,
        DateOnly? End, int Days, short Travelers, string? Budget, IReadOnlyList<Category> Interests, TripPreferences Preferences);
    public sealed record UnsavedPlan(string English, string Arabic, int Days);
    public sealed record PlanPage(PlanInput? Draft, TripSummary? Summary, UnsavedPlan? Unsaved, List<Place> Places, List<Category> Categories, PlanOffers Offers);
    public sealed record PlanOffers(IReadOnlyList<TravelerAiPlanner.Offer> Ranked, OfferCards Cards, List<Category> Categories, bool Past = false);
    public sealed record DaysEditor(IReadOnlyList<ItineraryDay> Days, DateOnly? Start, bool Editable);
    public sealed record OfferCards(IReadOnlyList<SupplierCatalogService.CatalogItem> Services, IReadOnlyList<PublishedPackageCatalog.PublicPackage> Packages,
        IReadOnlyDictionary<Guid, PlanOfferSelection> OfferSelections);
    public sealed record SavedPlanPage(TripPlan Plan, TripSummary Summary, IReadOnlyList<ItineraryDay> Days, PlanOffers Offers, bool Edit);
    public sealed record Selection(string Kind, Guid Id, DateOnly Date, short Party, long? ReviewedTotal, string? ReturnTo = null);
    public sealed record Listing(string Title, string Details, Guid Partner, string Currency, byte Digits,
        long Price, short Capacity, DateOnly? FixedDate, bool PerPerson, string? TitleArabic = null, string? DetailsArabic = null,
        short? FixedPartySize = null);
    /// <summary>Taken holds the seats already held on each coming day, only for a service that counts by day.</summary>
    public sealed record Review(Selection Selection, Listing Listing, SeatAvailability.Seats Seats, IReadOnlyDictionary<DateOnly, int> Taken)
    {
        public int LeftOn(DateOnly day) => Seats.Daily ? Math.Max(0, Seats.Capacity - Taken.GetValueOrDefault(day)) : Seats.Full ? 0 : Seats.Left;
    }
    private sealed record ReservationDraft(Selection Selection, Listing Listing);
    public sealed record TripPage(List<TripPlan> Plans, List<Booking> Bookings, IReadOnlyDictionary<Guid, HashSet<Guid>> Signatures,
        IReadOnlyDictionary<Guid, string> Photos, IReadOnlyDictionary<Guid, string> Providers, IReadOnlyDictionary<Guid, DateOnly> LastDays);
    /// <summary>Both sides sign and pay first, so the earliest visit is tomorrow.</summary>
    private static DateOnly FirstVisit => Today.AddDays(1);

    private static DateOnly Today => DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, HostingService.JordanTime));

    [HttpGet("journey")]
    public IActionResult Journey() => View();

    // Always opens on empty questions. The same page with the itinerary below them is plan/result.
    [HttpGet("plan")]
    public async Task<IActionResult> Plan(CancellationToken ct)
    {
        UnsavedPlan? unsaved = null;
        if (await Draft(ct) is { } draft)
            unsaved = ItineraryDay.PlacesName(draft.Days!.Select(ItineraryDay.Read)) is { } name ? new UnsavedPlan(name.English, name.Arabic, draft.Days!.Length) : null;
        return await PlanView(null, unsaved, ct);
    }

    [HttpGet("plan/result")]
    public async Task<IActionResult> PlanResult(CancellationToken ct) =>
        await Draft(ct) is { } draft ? await PlanView(draft, null, ct) : RedirectToAction(nameof(Plan));

    // The current unsaved itinerary. Drafts from before days had places are ignored.
    private async Task<PlanInput?> Draft(CancellationToken ct) =>
        await Read<PlanInput>(PlanKey, ct) is { Days.Length: > 0, PlaceIds.Length: > 0 } draft && draft.Start >= Today &&
            ItineraryDay.Read(draft.Days[0]).AreaId is not null ? draft : null;

    private async Task<IActionResult> PlanView(PlanInput? draft, UnsavedPlan? unsaved, CancellationToken ct)
    {
        List<TravelerAiPlanner.Offer> offers = [];
        if (draft?.Days is { Length: > 0 } days)
            offers = await ai.Matches(draft.PlaceIds!, draft.Origin!, TripDays(days.Select(ItineraryDay.Read), draft.Start), draft.Travelers,
                draft.Budget, draft.Interests, ct);
        var places = await NarrativePlaceOptions.Load(db, ct, draft?.PlaceIds ?? []);
        var categories = await db.Categories.AsNoTracking().OrderBy(row => row.EnglishName).ToListAsync(ct);
        TripSummary? summary = null;
        if (draft?.Days is { } planned)
            summary = await Summary(null, draft.Arrival, draft.Start, draft.End, planned.Select(ItineraryDay.Read).ToList(), draft.Travelers, draft.Budget,
                categories.Where(row => draft.Interests?.Contains((short)row.CategoryId) == true).ToList(), Preferences(draft), ct);
        return View("Plan", new PlanPage(draft, summary, unsaved, places, categories, new PlanOffers(offers,
            await LoadOfferCards(offers, draft?.Travelers ?? 1, "/jordan/plan/result#matching-offers", ct), categories)));
    }

    private static TripPreferences Preferences(PlanInput draft) =>
        new(draft.Style, draft.With, draft.EasyWalking, draft.AvoidWater, draft.Note);

    private async Task<TripSummary> Summary(Place? place, string? from, DateOnly? start, DateOnly? end, IReadOnlyList<ItineraryDay> days, short travelers,
        decimal? budget, IReadOnlyList<Category> interests, TripPreferences preferences, CancellationToken ct)
    {
        var airport = FindArrivalAirport(from);
        var fromArabic = airport?.ArabicName ?? await db.Places.AsNoTracking().Where(row => row.EnglishName == from).Select(row => row.ArabicName).FirstOrDefaultAsync(ct);
        // The place itself is needed only for plans saved before days had an area.
        var name = ItineraryDay.PlacesName(days) ?? (place?.EnglishName ?? "Jordan", place?.ArabicName ?? "الأردن");
        var first = days.Select(day => day.Area).FirstOrDefault(area => area is not null) ?? (place is null ? null : JordanStops.AreaOf(place.EnglishName, place.Governorate));
        return new(name.English, name.Arabic, first?.Image, airport?.EnglishName ?? from, fromArabic ?? from,
            start, end, days.Count, travelers, budget?.ToString("0.###"), interests, preferences);
    }

    private static List<TravelerAiPlanner.TripDay> TripDays(IEnumerable<ItineraryDay> days, DateOnly start) =>
        days.Select((day, index) => new TravelerAiPlanner.TripDay(index + 1, start.AddDays(index), day.AreaId,
            day.Drives.Any(drive => drive.Minutes >= ItineraryBuilder.LongDrive))).ToList();

    private async Task<OfferCards> LoadOfferCards(List<TravelerAiPlanner.Offer> offers, short travelers, string returnTo, CancellationToken ct)
    {
        var serviceIds = offers.Where(offer => offer.Kind == "service").Select(offer => offer.Id).ToArray();
        var packageIds = offers.Where(offer => offer.Kind == "package").Select(offer => offer.Id).ToArray();
        var services = serviceIds.Length == 0 ? [] : await catalog.PublicAsync(ct, serviceIds);
        var packages = packageIds.Length == 0 ? [] : await PublishedPackageCatalog.LoadAsync(db,
            AgencyPackageAvailability.Published(db, DateTime.UtcNow).Where(row => packageIds.Contains(row.PackageId)), ct);
        var seats = await SeatAvailability.Packages(db, packageIds, null, ct);
        foreach (var (id, row) in await SeatAvailability.Services(db, serviceIds, null, ct)) seats[id] = row;
        ViewData["Seats"] = seats;
        var selections = offers.ToDictionary(offer => offer.Id, offer =>
            new PlanOfferSelection(offer.Kind, offer.Id, offer.Date, travelers, offer.Total, offer.Currency, returnTo));
        return new OfferCards(
            services.OrderBy(item => Array.IndexOf(serviceIds, item.Id)).ToList(),
            packages.OrderBy(item => Array.IndexOf(packageIds, item.Id)).ToList(), selections);
    }

    [HttpPost("plan/generate")]
    [EnableRateLimiting("roamly-ai")]
    public async Task<IActionResult> GeneratePlan(PlanInput input, CancellationToken ct)
    {
        if (User.Identity?.IsAuthenticated == true && !User.IsInRole("Traveler")) return Forbid();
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

        var placeIds = (input.PlaceIds ?? []).Distinct().ToArray();
        var places = await db.Places.AsNoTracking().Where(row => placeIds.Contains(row.PlaceId) && row.IsActive).ToListAsync(ct);
        var ids = (input.Interests ?? []).Distinct().ToArray();
        var interests = await db.Categories.Where(row => ids.Contains(row.CategoryId)).ToListAsync(ct);
        var length = input.End.DayNumber - input.Start.DayNumber + 1;
        if (!ModelState.IsValid || placeIds.Length == 0 || places.Count != placeIds.Length || input.Origin is not ("Local" or "Inbound") ||
            string.IsNullOrWhiteSpace(input.Arrival) || input.Arrival.Length > 200 || input.Start < Today ||
            length is < 1 or > 30 || (input.With is not null && !TripPreferences.Companions.Contains(input.With)) || input.Travelers is < 1 or > 100 || input.Budget is < 0 or > 100000 ||
            input.Style is not ("Relaxed" or "Balanced" or "Active") || input.Note?.Length > 300 || ids.Length != interests.Count)
            return Error("Plan", "Check your dates, destination and trip details.");

        var areas = places.Select(place => JordanStops.AreaOf(place.EnglishName, place.Governorate)?.Id).OfType<string>().Distinct().ToArray();
        if (areas.Length != places.Count) return Error("Plan", "Choose a destination from the list.");
        if (areas.Length > length) return Error("Plan", "You chose more places than days. Add days or choose fewer places.");

        var note = string.IsNullOrWhiteSpace(input.Note) ? null : input.Note.Trim();
        input = input with { PlaceIds = placeIds, Interests = ids, Note = note, Days = null, WithoutAi = false };
        var start = input.Origin == "Inbound" ? input.Arrival! : await StartArea(input.Arrival!, ct) ?? areas[0];
        var request = new ItineraryBuilder.Request(start, areas, length, input.Style!, ids, input.EasyWalking, input.AvoidWater);

        // The trip stays in the places the traveler chose. The AI only chooses among the stops inside them.
        var choice = await ai.Choose(AiTrip(input, areas, length), areas, ct);
        if (choice is not null)
        {
            input = input with { EasyWalking = input.EasyWalking || (note is not null && choice.EasyWalking), AvoidWater = input.AvoidWater || (note is not null && choice.AvoidWater) };
            request = request with { EasyWalking = input.EasyWalking, AvoidWater = input.AvoidWater, Picks = choice.Stops };
        }
        var days = ItineraryBuilder.Build(request);
        await Write(PlanKey, PlanKey, input with { Days = days.Select(day => day.ToString()).ToArray(), WithoutAi = choice is null }, ct);
        return LocalRedirect("/jordan/plan/result#your-plan");
    }

    private static TravelerAiPlanner.Trip AiTrip(PlanInput input, IEnumerable<string> areas, int days) => new(
        FindArrivalAirport(input.Arrival)?.EnglishName ?? input.Arrival!, areas.Select(id => JordanStops.FindArea(id)!.English).ToArray(), days, input.Travelers, input.With, input.Style!,
        (input.Interests ?? []).Select(TravelerAiPlanner.Interest).ToArray(), input.Budget, input.EasyWalking, input.AvoidWater, input.Note);

    // Writes the AI's texts for the next few days of the draft. The page calls it again until every day has one.
    [HttpPost("plan/describe")]
    [EnableRateLimiting("trip-texts")]
    public async Task<IActionResult> DescribePlan(string? language, CancellationToken ct)
    {
        const int daysAtOnce = 2;
        var draft = await Read<PlanInput>(PlanKey, ct);
        if (draft?.Days is null || language is not ("ar" or "en")) return BadRequest();
        var days = draft.Days.Select(ItineraryDay.Read).ToList();
        var waiting = days.Select((day, index) => (Number: index + 1, Day: day))
            .Where(row => row.Day.Visits.Count > 0 && row.Day.About?.Language != language).ToList();
        var next = waiting.Take(daysAtOnce).ToList();
        if (next.Count == 0) return Json(new { more = false });
        var texts = await ai.Describe(AiTrip(draft, days.Select(day => day.AreaId).OfType<string>().Distinct(), days.Count), next, language == "ar", ct);
        if (texts.Count == 0) return Json(new { more = false });
        foreach (var (number, text) in texts) days[number - 1] = days[number - 1] with { About = new(language, text) };
        await Update(PlanKey, draft with { Days = days.Select(day => day.ToString()).ToArray() }, ct);
        return Json(new { days = texts.Select(row => new { number = row.Key, text = row.Value }), more = waiting.Count > next.Count && texts.Count == next.Count });
    }

    // Moves one day of a posted plan to another area. Null means the request does not make sense.
    private static string[]? MoveDay(string[] days, int number, string? area, TripPreferences preferences, short[] interests)
    {
        var read = days.Select(ItineraryDay.Read).ToList();
        if (number < 1 || number > read.Count || JordanStops.FindArea(area) is null || read[0].AreaId is not { } first) return null;
        var start = read[0].Drives.FirstOrDefault(drive => drive.To == first)?.From ?? first;
        return ItineraryBuilder.MoveDay(new(start, [first], read.Count, preferences.Pace ?? "Balanced", interests, preferences.EasyWalking, preferences.AvoidWater),
            read, number - 1, area!).Select(day => day.ToString()).ToArray();
    }

    private async Task<string?> StartArea(string name, CancellationToken ct)
    {
        var place = await db.Places.AsNoTracking().Where(row => row.IsActive && (row.EnglishName == name || row.ArabicName == name))
            .Select(row => new { row.EnglishName, row.Governorate }).FirstOrDefaultAsync(ct);
        return place is null ? null : JordanStops.AreaOf(place.EnglishName, place.Governorate)?.Id;
    }

    // Keeps only known stops and a short note, whatever the browser sent.
    private static string[]? CleanDays(string[]? days, int count)
    {
        if (days?.Length != count) return null;
        var read = days.Select(ItineraryDay.Read).ToArray();
        return read.Any(day => day.Note.Length > ItineraryDay.NoteLimit) ? null : read.Select(day => day.ToString()).ToArray();
    }

    [HttpPost("plan/save")]
    public async Task<IActionResult> SavePlan(string[]? days, int? moveDay, string? moveTo, CancellationToken ct)
    {
        var input = await Read<PlanInput>(PlanKey, ct);
        if (input?.Days is null || input.Origin is null) return Error("Plan", "This draft has expired. Build your itinerary again.");
        if (input.Start < Today) return Error("Plan", "Check your dates, destination and trip details.");
        if (CleanDays(days, input.Days.Length) is not { } cleaned) return Error(nameof(PlanResult), "Shorten your note for each day to 1000 characters or less.");
        if (moveDay is int number)
        {
            if (MoveDay(cleaned, number, moveTo, Preferences(input), input.Interests ?? []) is not { } moved) return Error(nameof(PlanResult), "Choose a place from the list.");
            await Write(PlanKey, PlanKey, input with { Days = moved }, ct);
            return LocalRedirect($"/jordan/plan/result#day-{number}");
        }
        input = input with { Days = cleaned };
        await Write(PlanKey, PlanKey, input, ct);
        var planned = cleaned.Select(ItineraryDay.Read).ToList();
        // The chosen places in the order of the trip, each with the days spent there.
        var chosenIds = input.PlaceIds ?? [];
        var stops = (await db.Places.AsNoTracking().Where(row => chosenIds.Contains(row.PlaceId)).ToListAsync(ct)).Select(place =>
        {
            var area = JordanStops.AreaOf(place.EnglishName, place.Governorate)?.Id;
            return (place.PlaceId, First: planned.FindIndex(day => day.AreaId == area), Last: planned.FindLastIndex(day => day.AreaId == area));
        }).OrderBy(row => row.First < 0).ThenBy(row => row.First).ToList();
        var chosen = input.Interests ?? [];
        var interests = await db.Categories.Where(row => chosen.Contains(row.CategoryId)).ToListAsync(ct);
        var traveler = await Traveler(ct);
        if (traveler is null) return User.Identity?.IsAuthenticated == true ? Forbid() : Redirect(SignInUrl + "jordan-plan");

        var trip = new TripPlan
        {
            TravelerId = traveler.Value, Origin = input.Origin, ArrivalDetails = input.Origin == "Inbound" ? FindArrivalAirport(input.Arrival)?.EnglishName : input.Arrival, Preferences = Preferences(input).ToString(),
            Title = (ItineraryDay.PlacesName(planned)?.English ?? "Jordan") + " itinerary", StartDate = input.Start, EndDate = input.End, Travelers = input.Travelers,
            CurrencyCode = "JOD", BudgetMinor = (long?)(input.Budget * 1000), Categories = interests,
            TripPlanStops = stops.Select((stop, index) => new TripPlanStop { StopNumber = (short)(index + 1), PlaceId = stop.PlaceId,
                StartDate = stop.First < 0 ? null : input.Start.AddDays(stop.First), EndDate = stop.Last < 0 ? null : input.Start.AddDays(stop.Last) }).ToList(),
            TripPlanDays = cleaned.Select((day, index) => new TripPlanDay { DayNumber = (short)(index + 1), Title = $"Day {index + 1}", Details = day }).ToList()
        };
        db.TripPlans.Add(trip);
        await db.SaveChangesAsync(ct);
        Clear(PlanKey);
        TempData["HostingNotice"] = "Your itinerary is saved in My Trips.";
        return RedirectToAction(nameof(SavedPlan), new { id = trip.TripPlanId });
    }

    [HttpGet("reserve/{kind}/{id:guid}")]
    public async Task<IActionResult> Reserve(string kind, Guid id, DateOnly? date, short? party, string? returnTo, CancellationToken ct)
    {
        var listing = await Find(kind, id, ct);
        if (listing is null) return NotFound();
        var selectedDate = listing.FixedDate ?? (date is DateOnly requested && requested >= FirstVisit ? requested : FirstVisit);
        var selectedParty = listing.FixedPartySize ?? (party is > 0 && party <= listing.Capacity ? party.Value : (short)1);
        var page = await WithSeats(new Selection(kind, id, selectedDate, selectedParty, null, OfferReturnPath(returnTo)), listing, ct);
        // Without a chosen date, the page opens on the first day that has room.
        if (page.Seats.Daily && date is null)
            for (var step = 0; step < 366 && page.LeftOn(page.Selection.Date) < selectedParty; step++)
                page = page with { Selection = page.Selection with { Date = page.Selection.Date.AddDays(1) } };
        return View(page);
    }

    private async Task<Review> WithSeats(Selection selection, Listing listing, CancellationToken ct)
    {
        var traveler = await Traveler(ct);
        var seats = (selection.Kind == "package" ? await SeatAvailability.Packages(db, [selection.Id], traveler, ct)
            : await SeatAvailability.Services(db, [selection.Id], traveler, ct))[selection.Id];
        return new Review(selection, listing, seats, seats.Daily ? await SeatAvailability.TakenByDay(db, selection.Id, ct) : new Dictionary<DateOnly, int>());
    }

    private string? OfferReturnPath(string? path)
    {
        if (path is not { Length: > 0 and <= 1200 } || !Url.IsLocalUrl(path)) return null;
        var route = path.Split('?', '#')[0];
        return route is "/jordan/plan/result" or "/jordan/offers" or "/jordan/packages" or "/experiences/local" ||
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
        return View("Reserve", await WithSeats(selection, listing, ct));
    }

    [HttpPost("reserve")]
    public async Task<IActionResult> Reserve(Selection selection, CancellationToken ct)
    {
        selection = selection with { ReturnTo = OfferReturnPath(selection.ReturnTo) };
        var listing = await Find(selection.Kind, selection.Id, ct);
        if (listing is null) return Error("Journey", "This listing is no longer available.");
        if (await PartnerSignatures.Missing(db, selection.Kind, selection.Id, ct))
            return Error("Reserve", "This offer opens for booking soon. Choose another one for now.", new { selection.Kind, selection.Id, selection.ReturnTo });
        var total = listing.PerPerson ? listing.Price * selection.Party : listing.Price;
        if (!ModelState.IsValid || selection.Party < 1 || selection.Party > listing.Capacity ||
            (listing.FixedPartySize is short group && selection.Party != group) ||
            selection.Date < FirstVisit || (listing.FixedDate is DateOnly day && day != selection.Date))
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
        if (existing is not null) return NextStep(existing);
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
            PaymentExpiresUtc = requiresPayment ? BookingSignatures.Deadline(now, selection.Date) : null, ConfirmedUtc = requiresPayment ? null : now,
            TermsSnapshotJson = JsonSerializer.Serialize(new { listing.Details, listing.DetailsArabic, selection.Date, selection.Party, Total = total })
        };
        db.Bookings.Add(booking);
        if (BookingSignatures.Required(booking))
            BookingSignatures.Notify(db, listing.Partner, booking.BookingId, "requested",
                "A booking is waiting for your signature.", $"/agreements/booking/{booking.BookingId}");
        await db.SaveChangesAsync(ct);
        // Nobody signs a booking that checkout would refuse: the split between provider, host and Roamly must work first.
        if (requiresPayment && await allocations.Calculate(booking, ct) is null)
        {
            await transaction.RollbackAsync(ct);
            return Error("Resume", "This offer cannot be booked right now. Message the provider or choose another offer.");
        }
        await transaction.CommitAsync(ct);
        Clear(ReserveKey);
        if (!requiresPayment) TempData["HostingNotice"] = "Booking confirmed. No payment was collected.";
        return NextStep(booking);
    }

    // A new booking opens on the step that comes next: the agreement.
    private IActionResult NextStep(Booking booking) => booking.Status != "PendingPayment" ? RedirectToAction(nameof(Trips)) :
        LocalRedirect(BookingSignatures.Required(booking) ? $"/agreements/booking/{booking.BookingId}" : $"/checkout/bookings/{booking.BookingId}");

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
        var ids = bookings.Where(BookingSignatures.Required).Select(row => row.BookingId).ToArray();
        var signed = await db.AgreementSignatures.AsNoTracking()
            .Where(row => row.AgreementKind == "booking" && ids.Contains(row.AgreementId))
            .Select(row => new { row.AgreementId, row.SignerId }).ToListAsync(ct);
        await this.ShowArabicTitles(db, bookings.Select(row => row.BookingId), ct);
        return View(new TripPage(
            await db.TripPlans.AsNoTracking().AsSplitQuery().Include(row => row.TripPlanDays).Include(row => row.TripPlanStops).ThenInclude(row => row.Place)
                .Where(row => row.TravelerId == traveler).OrderByDescending(row => row.SavedUtc).ToListAsync(ct),
            bookings, signed.GroupBy(row => row.AgreementId).ToDictionary(group => group.Key, group => group.Select(row => row.SignerId).ToHashSet()),
            await BookingDesk.Photos(db, db.Bookings.Where(row => row.TravelerId == traveler), ct),
            await db.PartnerProfiles.Where(row => db.Bookings.Any(booking => booking.TravelerId == traveler && booking.PartnerId == row.AccountId))
                .ToDictionaryAsync(row => row.AccountId, row => row.BusinessName, ct),
            await BookingDesk.LastDays(db.Bookings.Where(row => row.TravelerId == traveler), ct)));
    }

    [HttpGet("my-trips/{id:guid}")]
    public async Task<IActionResult> SavedPlan(Guid id, bool edit, CancellationToken ct)
    {
        var traveler = await Traveler(ct);
        if (traveler is null) return Challenge();
        var plan = await db.TripPlans.AsNoTracking().AsSplitQuery()
            .Include(row => row.TripPlanDays).Include(row => row.TripPlanStops).ThenInclude(row => row.Place)
            .Include(row => row.Categories).Include(row => row.CurrencyCodeNavigation)
            .SingleOrDefaultAsync(row => row.TripPlanId == id && row.TravelerId == traveler, ct);
        if (plan is null) return NotFound();

        var days = plan.TripPlanDays.OrderBy(day => day.DayNumber).Select(day => ItineraryDay.Read(day.Details)).ToList();
        var past = plan.EndDate < Today;
        List<TravelerAiPlanner.Offer> matches = [];
        if (!edit && !past && plan.StartDate is DateOnly start && plan.TripPlanStops.OrderBy(stop => stop.StopNumber).FirstOrDefault()?.Place is { } place)
        {
            // Plans saved before days had an area are spent at the chosen destination.
            var fallback = JordanStops.AreaOf(place.EnglishName, place.Governorate)?.Id;
            var upcoming = TripDays(days.Select(day => day.AreaId is null ? day with { AreaId = fallback } : day), start)
                .Where(day => day.Date >= Today).ToList();
            matches = await ai.Matches([place.PlaceId], plan.Origin, upcoming, plan.Travelers,
                plan.CurrencyCode == "JOD" ? plan.BudgetMinor / 1000m : null, plan.Categories.Select(row => (short)row.CategoryId).ToArray(), ct);
        }
        var cards = await LoadOfferCards(matches, plan.Travelers, $"/jordan/my-trips/{id}#matching-offers", ct);
        return View(await SavedPage(plan, days, new PlanOffers(matches, cards, plan.Categories.ToList(), past), edit && !past, ct));
    }

    private async Task<SavedPlanPage> SavedPage(TripPlan plan, IReadOnlyList<ItineraryDay> days, PlanOffers offers, bool edit, CancellationToken ct)
    {
        var digits = plan.CurrencyCodeNavigation?.MinorUnitDigits ?? 3;
        var summary = await Summary(plan.TripPlanStops.OrderBy(stop => stop.StopNumber).FirstOrDefault()?.Place, plan.ArrivalDetails, plan.StartDate, plan.EndDate,
            days, plan.Travelers, plan.BudgetMinor / (decimal)Math.Pow(10, digits), plan.Categories.ToList(), TripPreferences.Read(plan.Preferences), ct);
        return new(plan, summary, days, offers, edit);
    }

    [HttpPost("my-trips/{id:guid}/days")]
    public async Task<IActionResult> UpdateSavedPlan(Guid id, string[]? days, int? moveDay, string? moveTo, CancellationToken ct)
    {
        var traveler = await Traveler(ct);
        if (traveler is null) return Challenge();
        var plan = await db.TripPlans.AsSplitQuery().Include(row => row.TripPlanDays).Include(row => row.TripPlanStops).ThenInclude(row => row.Place)
            .Include(row => row.Categories).Include(row => row.CurrencyCodeNavigation)
            .SingleOrDefaultAsync(row => row.TripPlanId == id && row.TravelerId == traveler, ct);
        if (plan is null) return NotFound();
        if (CleanDays(days, plan.TripPlanDays.Count) is not { } cleaned)
            return Error(nameof(SavedPlan), "Shorten your note for each day to 1000 characters or less.", new { id, edit = true });
        if (moveDay is int number)
        {
            // Nothing is stored yet: the edit page opens again with the moved day, and Save changes keeps it.
            if (MoveDay(cleaned, number, moveTo, TripPreferences.Read(plan.Preferences), plan.Categories.Select(row => (short)row.CategoryId).ToArray()) is not { } moved)
                return Error(nameof(SavedPlan), "Choose a place from the list.", new { id, edit = true });
            ViewData["MovedDay"] = number;
            return View(nameof(SavedPlan), await SavedPage(plan, moved.Select(ItineraryDay.Read).ToList(),
                new PlanOffers([], await LoadOfferCards([], plan.Travelers, "", ct), []), true, ct));
        }
        foreach (var (day, text) in plan.TripPlanDays.OrderBy(day => day.DayNumber).Zip(cleaned)) day.Details = text;
        await db.SaveChangesAsync(ct);
        TempData["HostingNotice"] = "Your changes are saved.";
        return RedirectToAction(nameof(SavedPlan), new { id });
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
        TempData["HostingNotice"] = "Your itinerary is deleted.";
        return RedirectToAction(nameof(Trips), new { tab = "itineraries" });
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
            var groupSize = await db.CoordinationRequests.Where(row => row.PackageId == id && row.Status == "Confirmed" && !row.PerPerson)
                .Select(row => (short?)row.GroupSize).FirstOrDefaultAsync(ct);
            return new Listing(package.Title, details, package.AgencyId, package.CurrencyCode, package.CurrencyCodeNavigation.MinorUnitDigits,
                package.PriceMinor, package.Capacity!.Value, package.StartDate, true, package.TitleArabic, detailsArabic, groupSize);
        }
        if (kind != "service") return null;
        var item = (await catalog.PublicAsync(ct)).SingleOrDefault(row => row.Id == id);
        if (item?.Capacity is not short capacity || item.PriceMinor <= 0) return null;
        var partner = await db.SupplierServices.Where(row => row.ServiceId == id).Select(row => row.SupplierId).SingleAsync(ct);
        var date = item.StartsUtc is DateTime start ? DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(start, HostingService.JordanTime)) : (DateOnly?)null;
        // A host agreed to cook for one group size, so the booking keeps it.
        var hostedGroup = await db.HostingRequests.Where(row => row.ServiceId == id && row.Status == "Accepted")
            .Select(row => (short?)row.PartySize).FirstOrDefaultAsync(ct);
        return new Listing(item.Title, item.Description, partner, item.Currency, item.Digits, item.PriceMinor, capacity, date,
            item.PricingUnit == "Person", item.TitleArabic, item.DescriptionArabic, hostedGroup);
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

    // Changes the current draft in place, so its cookie and lifetime stay the same.
    private async Task Update<T>(string key, T value, CancellationToken ct)
    {
        if (!Guid.TryParseExact(Request.Cookies[CookieName(key)], "N", out var id)) return;
        var json = JsonSerializer.Serialize(value);
        await db.TravelerContinuations.Where(row => row.Id == id && row.TravelerId == null)
            .ExecuteUpdateAsync(row => row.SetProperty(draft => draft.PayloadJson, json), ct);
    }

    private void Clear(string key) => Response.Cookies.Delete(CookieName(key), new CookieOptions { Path = "/jordan" });
    private static string CookieName(string key) => $"Roamly.Traveler.{key}";
}
