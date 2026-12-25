using Roamly.Web.Services.Itineraries;
using Microsoft.EntityFrameworkCore;
using Roamly.Web.Data;
using Roamly.Web.Services.Catalog;
using Roamly.Web.Services.Hosting;

namespace Roamly.Web.Services.AI;

public sealed class RoleAiContext(RoamlyDbContext db, SupplierCatalogService catalog, TravelerLookupPlanner planner)
{
    public sealed record Record(Guid Id, string Label, string Status, string? ArabicLabel = null);
    public sealed record Context(string Task, object Facts, string? RecordSummary = null);
    public sealed record PublicOffer(string Title, string Destination, string Kind, decimal Price, string Currency, string Unit);
    public sealed record PublicOfferList(string? Note, PublicOffer[] Offers);

    public async Task<PublicOfferList> PublicOffers(string question, string? previousQuestion, bool arabic, CancellationToken ct)
    {
        var places = await db.Places.AsNoTracking().Where(row => row.IsActive)
            .Select(row => new { row.PlaceId, row.EnglishName, row.ArabicName, row.Governorate }).ToListAsync(ct);
        var asked = SearchText.Normalize(question);
        var combined = asked + " " + SearchText.Normalize(previousQuestion ?? "");
        bool Names(string text, string english, string arabicName) => text.Contains(SearchText.Normalize(english), StringComparison.Ordinal) ||
            text.Contains(SearchText.Normalize(arabicName), StringComparison.Ordinal);
        var selected = places.Where(place => Names(asked, place.EnglishName, place.ArabicName)).ToArray();
        if (selected.Length == 0) selected = places.Where(place => Names(combined, place.EnglishName, place.ArabicName)).ToArray();
        // "Jerash" also means the ruins of Jerash: without an offer at the exact place, look through its whole area.
        var found = await Offers(selected.Select(place => place.PlaceId).ToArray(), arabic, ct);
        if (selected.Length > 0)
        {
            var areas = selected.Select(place => JordanStops.AreaOf(place.EnglishName, place.Governorate)).Where(area => area is not null).ToArray();
            var nearby = places.Where(place => areas.Contains(JordanStops.AreaOf(place.EnglishName, place.Governorate))).Select(place => place.PlaceId).ToArray();
            if (found.Length == 0 && nearby.Length > 0) found = await Offers(nearby, arabic, ct);
        }
        if (found.Length > 0 || selected.Length == 0) return new PublicOfferList(null, found);
        var names = string.Join(", ", selected.Select(place => arabic ? place.ArabicName : place.EnglishName));
        var elsewhere = await Offers([], arabic, ct);
        return new PublicOfferList(elsewhere.Length == 0 ? null
            : $"No published offers for {names}. Say so, then mention that the listed offers are in the other destinations shown.", elsewhere);
    }

    /// <summary>"I want to book in Wadi Rum": the real offers of the named place, or null when no place or no offer matches.</summary>
    public async Task<string?> OffersToBook(string question, bool arabic, CancellationToken ct)
    {
        var asked = SearchText.Normalize(question);
        if (!new[] { "book", "reserve", "احجز", "حجز" }.Any(word => asked.Contains(word, StringComparison.Ordinal)) ||
            asked.Contains("حجوز", StringComparison.Ordinal) || asked.Contains("booking", StringComparison.Ordinal) ||
            !JordanStops.NamedIn(question).Any()) return null;
        if (await PublicOffers(question, null, arabic, ct) is not { Note: null, Offers.Length: > 0 } found) return null;
        var lines = found.Offers.Select(row => $"• {row.Title} · " + (arabic
            ? $"{row.Price:0.###} د.أ. {(row.Unit == "Person" ? "للشخص" : "للمجموعة")}" : $"{row.Price:0.###} {row.Currency} per {(row.Unit == "Person" ? "person" : "group")}"));
        return arabic
            ? $"لقيتلك هالعروض المتاحة:\n{string.Join('\n', lines)}\nاختار اللي عجبك من «الخدمات والباقات»، حدّد التاريخ وعدد الأشخاص، وابعت طلب الحجز."
            : $"These offers are open now:\n{string.Join('\n', lines)}\nChoose one in Services and packages, set the date and guests, and send the booking request.";
    }

    private async Task<PublicOffer[]> Offers(int[] ids, bool arabic, CancellationToken ct)
    {
        // Sold-out offers are never recommended.
        var full = await SeatAvailability.FullOffers(db, ct);
        var services = (await catalog.PublicAsync(ct)).Where(row => row.PriceMinor > 0 && row.Capacity > 0 && !full.Contains(row.Id) &&
            (ids.Length == 0 || ids.Contains(row.PlaceId))).Take(4)
            .Select(row => new PublicOffer(arabic ? row.TitleArabic ?? row.Title : row.Title, arabic ? row.ArabicPlace : row.Place, "Service", row.PriceMinor / (decimal)Math.Pow(10, row.Digits),
                row.Currency, row.PricingUnit));
        var packages = await AgencyPackageAvailability.Published(db, DateTime.UtcNow)
            .Where(row => (ids.Length == 0 || ids.Contains(row.PlaceId)) && !full.Contains(row.PackageId))
            .OrderBy(row => row.StartDate).Take(4).Select(row => new { Title = arabic ? row.TitleArabic ?? row.Title : row.Title,
                Destination = arabic ? row.Place.ArabicName : row.Place.EnglishName, row.PriceMinor, row.CurrencyCode, row.CurrencyCodeNavigation.MinorUnitDigits }).ToListAsync(ct);
        return services.Concat(packages.Select(row => new PublicOffer(row.Title, row.Destination, "Package",
            row.PriceMinor / (decimal)Math.Pow(10, row.MinorUnitDigits), row.CurrencyCode, "Person"))).ToArray();
    }

    /// <summary>A compact picture of everything this role may see, so the assistant can answer and write without a chosen record.</summary>
    public async Task<object> Snapshot(string role, Guid owner, bool arabic, CancellationToken ct)
    {
        string Money(long minor) => (minor / 1000m).ToString("0.###", System.Globalization.CultureInfo.InvariantCulture) + (arabic ? " دينار" : " JOD");
        var today = TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, HostingService.JordanTime).ToString("yyyy-MM-dd");
        switch (role)
        {
            case "Supplier":
            {
                var services = await db.SupplierServices.Where(row => row.SupplierId == owner).OrderByDescending(row => row.UpdatedUtc).Take(40)
                    .Select(row => new { row.Title, row.TitleArabic, Place = row.Place.EnglishName, PlaceArabic = row.Place.ArabicName, row.PriceMinor, row.Capacity, row.Status, row.Description }).ToListAsync(ct);
                return new { Today = today, Services = services.Select(row => $"{(arabic ? row.TitleArabic ?? row.Title : row.Title)} | {(arabic ? row.PlaceArabic : row.Place)} | {Money(row.PriceMinor)} | {row.Capacity} | {row.Status} | {(row.Description.Length > 160 ? row.Description[..160] : row.Description)}"),
                    Bookings = await db.Bookings.Where(row => row.PartnerId == owner).GroupBy(row => row.Status).Select(group => new { Status = group.Key, Count = group.Count() }).ToListAsync(ct),
                    HostingRequests = await db.HostingRequests.Where(row => row.SupplierId == owner).GroupBy(row => row.Status).Select(group => new { Status = group.Key, Count = group.Count() }).ToListAsync(ct) };
            }
            case "Agency":
            {
                var packages = await db.AgencyPackages.Where(row => row.AgencyId == owner).OrderBy(row => row.StartDate).Take(30)
                    .Select(row => new { row.Title, row.TitleArabic, row.StartDate, row.EndDate, row.Capacity, row.PriceMinor, row.Status,
                        Days = row.PackageDays.OrderBy(day => day.DayNumber).Select(day => arabic ? day.TitleArabic ?? day.Title : day.Title).ToList() }).ToListAsync(ct);
                return new { Today = today, Packages = packages.Select(row => $"{(arabic ? row.TitleArabic ?? row.Title : row.Title)} | {row.StartDate:yyyy-MM-dd}..{row.EndDate:yyyy-MM-dd} | {Money(row.PriceMinor)} | {row.Capacity} | {row.Status} | {row.Days.Count} days: {string.Join(", ", row.Days)}"),
                    Bookings = await db.Bookings.Where(row => row.PartnerId == owner).GroupBy(row => row.Status).Select(group => new { Status = group.Key, Count = group.Count() }).ToListAsync(ct),
                    ActivityRequests = await db.CoordinationRequests.Where(row => row.AgencyId == owner).GroupBy(row => row.Status).Select(group => new { Status = group.Key, Count = group.Count() }).ToListAsync(ct) };
            }
            case "Host":
            {
                var requests = await db.HostingRequests.Where(row => row.HostId == owner).OrderByDescending(row => row.StartsUtc).Take(12)
                    .Select(row => new { row.Dish, row.PartySize, row.StartsUtc, row.FeeMinor, row.Status, row.DietaryNotes }).ToListAsync(ct);
                return new { Today = today, Dishes = await db.LocalHostProfiles.Where(row => row.Id == owner).Select(row => row.TraditionalDishes).FirstOrDefaultAsync(ct),
                    Requests = requests.Select(row => $"{row.Dish} | {TimeZoneInfo.ConvertTimeFromUtc(row.StartsUtc, HostingService.JordanTime):yyyy-MM-dd HH:mm} | {row.PartySize} | {Money(row.FeeMinor)} | {row.Status} | {row.DietaryNotes}") };
            }
            case "Admin":
                return new { Today = today,
                    Accounts = await db.Accounts.GroupBy(row => row.RoleCode).Select(group => new { Role = group.Key, Count = group.Count() }).ToListAsync(ct),
                    Applications = await db.AccountReviews.GroupBy(row => row.Status).Select(group => new { Status = group.Key, Count = group.Count() }).ToListAsync(ct),
                    Bookings = await db.Bookings.GroupBy(row => row.Status).Select(group => new { Status = group.Key, Count = group.Count() }).ToListAsync(ct),
                    RefundsWaiting = await db.BookingRefunds.CountAsync(row => row.Status == "Requested", ct),
                    PublishedServices = await db.SupplierServices.CountAsync(row => row.Status == "Published", ct),
                    PublishedPackages = await db.AgencyPackages.CountAsync(row => row.Status == "Published", ct) };
            default:
            {
                var offers = await PublicOffers("", null, arabic, ct);
                return new { Today = today, Destinations = await db.SupplierServices.Where(row => row.Status == "Published")
                    .Select(row => arabic ? row.Place.ArabicName : row.Place.EnglishName).Distinct().ToListAsync(ct), SampleOffers = offers.Offers };
            }
        }
    }

    public Task<List<Record>> Records(string role, Guid owner, CancellationToken ct) => role switch
    {
        "Supplier" => db.SupplierServices.Where(row => row.SupplierId == owner).OrderByDescending(row => row.UpdatedUtc)
            .Select(row => new Record(row.ServiceId, row.Title, row.Status, row.TitleArabic)).ToListAsync(ct),
        "Agency" => db.AgencyPackages.Where(row => row.AgencyId == owner).OrderByDescending(row => row.UpdatedUtc)
            .Select(row => new Record(row.PackageId, row.Title, row.Status, row.TitleArabic)).ToListAsync(ct),
        "Host" => db.HostingRequests.Where(row => row.HostId == owner).OrderByDescending(row => row.StartsUtc)
            .Select(row => new Record(row.Id, row.Dish, row.Status, null)).ToListAsync(ct),
        "Admin" => db.AccountReviews.OrderByDescending(row => row.CreatedUtc)
            .Join(db.Accounts, review => review.AccountId, account => account.AccountId,
                (review, account) => new Record(review.Id, account.DisplayName, review.Status, null)).ToListAsync(ct),
        _ => Task.FromResult(new List<Record>())
    };

    public async Task<Context?> For(string role, Guid owner, Guid? selected, string question, CancellationToken ct,
        string? previousQuestion = null, string? language = null)
    {
        var arabic = language == "ar";
        switch (role)
        {
            case "Traveler":
                var lookup = await planner.Choose(question, previousQuestion, ct);
                var terms = lookup.Terms ?? [];
                static string Normalize(string value) => value.Replace("البتراء", "Petra", StringComparison.Ordinal)
                    .Replace("البترا", "Petra", StringComparison.Ordinal).Replace("البترة", "Petra", StringComparison.Ordinal)
                    .Replace("بترا", "Petra", StringComparison.Ordinal);
                bool Match(string value) => terms.Length == 0 ||
                    terms.Any(term => Normalize(value).Contains(Normalize(term), StringComparison.OrdinalIgnoreCase));

                var full = lookup.Source is "catalog" or "overview" ? await SeatAvailability.FullOffers(db, ct) : [];
                var services = lookup.Source is "catalog" or "overview"
                    ? (await catalog.PublicAsync(ct)).Where(row => !full.Contains(row.Id) && Match($"{row.Title} {row.TitleArabic} {row.Place} {row.ArabicPlace} {row.Branch} {row.ArabicBranch}")).Take(8)
                        .Select(row => new { Title = arabic ? row.TitleArabic ?? row.Title : row.Title,
                            Place = arabic ? row.ArabicPlace : row.Place, Branch = arabic ? row.ArabicBranch : row.Branch,
                            Price = row.PriceMinor / (decimal)Math.Pow(10, row.Digits),
                            row.Currency, row.PricingUnit, row.StartsUtc, row.Capacity }).ToArray()
                    : [];
                var places = lookup.Source is "places" or "overview"
                    ? await db.Places.Where(row => row.IsActive).OrderBy(row => row.EnglishName)
                        .Select(row => new { row.EnglishName, row.ArabicName, row.Governorate }).ToListAsync(ct)
                    : [];
                var published = lookup.Source is "catalog" or "overview"
                    ? await AgencyPackageAvailability.Published(db, DateTime.UtcNow).Where(row => !full.Contains(row.PackageId)).OrderBy(row => row.StartDate)
                        .Select(row => new { row.Title, row.TitleArabic, Destination = row.Place.EnglishName, Arabic = row.Place.ArabicName,
                            row.StartDate, row.EndDate, row.Audience, row.Capacity, row.CurrencyCode,
                            PriceMinorPerPerson = row.PriceMinor, Digits = row.CurrencyCodeNavigation.MinorUnitDigits }).ToListAsync(ct)
                    : [];
                var tripsQuery = db.TripPlans.Where(row => row.TravelerId == owner);
                var bookingQuery = db.Bookings.Where(row => row.TravelerId == owner);
                if (lookup.BookingStatus is string status)
                    bookingQuery = bookingQuery.Where(row => row.Status == status);
                var trips = lookup.Source is "trips" or "overview"
                    ? await tripsQuery.OrderByDescending(row => row.SavedUtc).Take(8)
                        .Select(row => new { row.Title, row.StartDate, row.EndDate, row.Travelers }).ToListAsync(ct)
                    : [];
                var bookings = lookup.Source is "bookings" or "overview"
                    ? await bookingQuery.OrderByDescending(row => row.CreatedUtc).Take(8)
                        .Select(row => new { row.OfferTitle, row.ServiceDate, row.Status, row.PartySize }).ToListAsync(ct)
                    : [];
                int? savedTripCount = lookup.Source == "trips" ? await tripsQuery.CountAsync(ct) : null;
                int? bookingCount = lookup.Source == "bookings" ? await bookingQuery.CountAsync(ct) : null;
                return new Context("Answer travel questions about Jordan and the traveler's own itinerary or bookings. Use the planner for date-specific matches. Published offers are not held or confirmed. Counts are account totals for the indicated status filter; displayed rows are recent records. Filter terms narrow published catalog or destination lookups.",
                    new
                    {
                        Source = lookup.Source, lookup.BookingStatus, PreviousQuestion = previousQuestion,
                        Places = places.Where(row => Match($"{row.EnglishName} {row.ArabicName} {row.Governorate}")).Take(16),
                        Services = services,
                        Packages = published.Where(row => Match($"{row.Title} {row.TitleArabic} {row.Destination} {row.Arabic}")).Take(8)
                            .Select(row => new { Title = arabic ? row.TitleArabic ?? row.Title : row.Title,
                                Destination = arabic ? row.Arabic : row.Destination, row.StartDate, row.EndDate, row.Audience, row.Capacity, row.CurrencyCode,
                                PricePerPerson = row.PriceMinorPerPerson / (decimal)Math.Pow(10, row.Digits) }),
                        SavedTripCount = savedTripCount, BookingCount = bookingCount, Trips = trips, Bookings = bookings
                    }, savedTripCount is int total
                        ? (arabic ? $"عدد الخطط المحفوظة في رحلاتي: {total}." : $"Saved plans in My Trips: {total}.")
                        : null);
            case "Supplier":
                var service = await db.SupplierServices.Where(row => row.ServiceId == selected && row.SupplierId == owner)
                    .Select(row => new { Title = arabic ? row.TitleArabic ?? row.Title : row.Title,
                        Details = arabic && row.DescriptionArabic != null ? row.DescriptionArabic.Substring(0, Math.Min(900, row.DescriptionArabic.Length)) :
                            row.Description.Substring(0, Math.Min(900, row.Description.Length)), row.Status,
                        Destination = arabic ? row.Place.ArabicName : row.Place.EnglishName,
                        Category = arabic ? row.Branch.ArabicName : row.Branch.EnglishName, row.PricingUnit, row.Capacity,
                        Price = row.PriceMinor / (decimal)Math.Pow(10, row.CurrencyCodeNavigation.MinorUnitDigits), row.CurrencyCode }).SingleOrDefaultAsync(ct);
                return service is null ? null : new Context("Help draft or improve the supplier's experience description. Use the recorded price and currency as written. Avoid promising missing arrangements.", new
                {
                    service.Title, service.Details, service.Status, service.Destination,
                    service.Category, service.PricingUnit, service.Capacity,
                    Price = service.Price.ToString("0.###", System.Globalization.CultureInfo.InvariantCulture),
                    Currency = arabic && service.CurrencyCode == "JOD" ? "دينار أردني" : service.CurrencyCode
                });
            case "Agency":
                var package = await db.AgencyPackages.Where(row => row.PackageId == selected && row.AgencyId == owner)
                    .Select(row => new { Title = arabic ? row.TitleArabic ?? row.Title : row.Title,
                        Details = arabic && row.DescriptionArabic != null ? row.DescriptionArabic.Substring(0, Math.Min(600, row.DescriptionArabic.Length)) :
                            row.Description.Substring(0, Math.Min(600, row.Description.Length)), row.Status,
                        Destination = arabic ? row.Place.ArabicName : row.Place.EnglishName, row.StartDate, row.EndDate, row.Audience,
                        Pickup = arabic ? row.PickupArabic ?? row.MeetingPoint : row.MeetingPoint,
                        Dropoff = arabic ? row.DropoffArabic ?? row.EndPoint : row.EndPoint,
                        Price = row.PriceMinor / (decimal)Math.Pow(10, row.CurrencyCodeNavigation.MinorUnitDigits), row.CurrencyCode, row.Capacity,
                        Days = row.PackageDays.OrderBy(day => day.DayNumber).Take(10).Select(day => new
                        {
                            day.DayNumber, Title = arabic ? day.TitleArabic ?? day.Title : day.Title, day.HotelName,
                            Transport = arabic ? day.TransportArabic ?? day.TransportDetails : day.TransportDetails,
                            Meals = arabic ? day.MealsArabic ?? day.Meals : day.Meals
                        })
                    }).SingleOrDefaultAsync(ct);
                if (package is null) return null;
                var itinerary = string.Join(" · ", package.Days.Select(day =>
                    arabic ? $"اليوم {day.DayNumber}: {day.Title}" : $"Day {day.DayNumber}: {day.Title}"));
                var packageSummary = itinerary.Length > 0 ? $"{package.Title} · {itinerary}" : null;
                return new Context("Suggest a revised day-by-day program or hotel search areas. Recorded hotels are just stored arrangements; never claim live room prices or availability.", package, packageSummary);
            case "Host":
                var request = await (from row in db.HostingRequests
                    join currency in db.Currencies on row.CurrencyCode equals currency.Code
                    where row.Id == selected && row.HostId == owner
                    select new { row.Dish, row.PartySize, row.StartsUtc, row.DietaryNotes,
                        Fee = row.FeeMinor / (decimal)Math.Pow(10, currency.MinorUnitDigits), row.CurrencyCode, row.Status }).SingleOrDefaultAsync(ct);
                if (request is null) return null;
                var jordanTime = TimeZoneInfo.ConvertTimeFromUtc(request.StartsUtc, Roamly.Web.Services.Hosting.HostingService.JordanTime);
                var hostSummary = arabic
                    ? $"الطبخة: {request.Dish} · الضيوف: {request.PartySize} · الموعد بتوقيت الأردن: {jordanTime:yyyy-MM-dd HH:mm} · أجر الاستضافة: {request.Fee:0.###} {(arabic && request.CurrencyCode == "JOD" ? "دينار أردني" : request.CurrencyCode)}."
                    : $"Dish: {request.Dish} · Guests: {request.PartySize} · Jordan time: {jordanTime:yyyy-MM-dd HH:mm} · Hosting fee: {request.Fee:0.###} {(arabic && request.CurrencyCode == "JOD" ? "دينار أردني" : request.CurrencyCode)}.";
                return new Context("Explain the recorded hosting request using labels only in the requested language. The fee is the agreed amount for hosting. The record does not establish payment. Never decide for the host or disclose private meeting details.", new
                {
                    request.Dish, request.PartySize,
                    JordanTime = jordanTime,
                    request.DietaryNotes, request.Fee, request.CurrencyCode, request.Status
                }, hostSummary);
            case "Admin":
                var review = await (from row in db.AccountReviews
                    join account in db.Accounts on row.AccountId equals account.AccountId
                    where row.Id == selected
                    select new { account.RoleCode, row.Status, row.ApplicationDetails, row.CreatedUtc,
                        HasBusinessRegistration = account.PartnerProfileAccount != null && account.PartnerProfileAccount.RegistrationNumber != null,
                        HasBusinessName = account.PartnerProfileAccount != null && account.PartnerProfileAccount.BusinessName != null })
                    .SingleOrDefaultAsync(ct);
                if (review is null) return null;
                var roleLabel = (review.RoleCode, language == "ar") switch
                {
                    ("Host", true) => "مضيفة محلية",
                    ("Host", false) => "Local host",
                    ("Supplier", true) => "مزوّد",
                    ("Supplier", false) => "Supplier",
                    ("Agency", true) => "مكتب سياحة وسفر",
                    ("Agency", false) => "Travel agency",
                    _ => review.RoleCode
                };
                var reviewLabel = (review.Status, arabic) switch
                {
                    ("Pending", true) => "قيد المراجعة",
                    ("Approved", true) => "مقبول",
                    ("Rejected", true) => "مرفوض",
                    _ => review.Status
                };
                var reviewSummary = arabic ? $"نوع الحساب: {roleLabel} · حالة الطلب: {reviewLabel}."
                    : $"Requested role: {roleLabel} · Review status: {reviewLabel}.";
                return new Context("Report the requested account role using RequestedAccountRole and the decision using ReviewStatus. ApplicationNotes describe the application and never define the account role. Only discuss business fields when BusinessRegistrationApplies is true. Do not infer eligibility or recommend a decision.", new
                {
                    RequestedAccountRole = roleLabel,
                    ReviewStatus = review.Status,
                    ApplicationNotes = review.ApplicationDetails,
                    BusinessRegistrationApplies = review.RoleCode is "Supplier" or "Agency",
                    BusinessRegistrationOnFile = review.RoleCode is "Supplier" or "Agency" ? review.HasBusinessRegistration : (bool?)null,
                    BusinessNameOnFile = review.RoleCode is "Supplier" or "Agency" ? review.HasBusinessName : (bool?)null
                }, reviewSummary);
            default: return null;
        }
    }
}
