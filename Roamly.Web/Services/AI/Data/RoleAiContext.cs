using Microsoft.EntityFrameworkCore;
using Roamly.Web.Data;
using Roamly.Web.Services.Catalog;

namespace Roamly.Web.Services.AI;

public sealed class RoleAiContext(RoamlyDbContext db, SupplierCatalogService catalog, TravelerLookupPlanner planner)
{
    public sealed record Record(Guid Id, string Label, string Status);
    public sealed record Context(string Task, object Facts);

    public Task<List<Record>> Records(string role, Guid owner, CancellationToken ct) => role switch
    {
        "Supplier" => db.SupplierServices.Where(row => row.SupplierId == owner).OrderByDescending(row => row.UpdatedUtc)
            .Select(row => new Record(row.ServiceId, row.Title, row.Status)).ToListAsync(ct),
        "Agency" => db.AgencyPackages.Where(row => row.AgencyId == owner).OrderByDescending(row => row.UpdatedUtc)
            .Select(row => new Record(row.PackageId, row.Title, row.Status)).ToListAsync(ct),
        "Host" => db.HostingRequests.Where(row => row.HostId == owner).OrderByDescending(row => row.StartsUtc)
            .Select(row => new Record(row.Id, row.Dish, row.Status)).ToListAsync(ct),
        "Admin" => db.AccountReviews.OrderByDescending(row => row.CreatedUtc)
            .Join(db.Accounts, review => review.AccountId, account => account.AccountId,
                (review, account) => new Record(review.Id, account.DisplayName, review.Status)).ToListAsync(ct),
        _ => Task.FromResult(new List<Record>())
    };

    public async Task<Context?> For(string role, Guid owner, Guid? selected, string question, CancellationToken ct, string? previousQuestion = null)
    {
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

                var services = lookup.Source is "catalog" or "overview"
                    ? (await catalog.PublicAsync(ct)).Where(row => Match($"{row.Title} {row.Place} {row.Branch}")).Take(8)
                        .Select(row => new { row.Title, row.Place, row.Branch, Price = row.PriceMinor / (decimal)Math.Pow(10, row.Digits),
                            row.Currency, row.PricingUnit, row.StartsUtc, row.Capacity }).ToArray()
                    : [];
                var places = lookup.Source is "places" or "overview"
                    ? await db.Places.Where(row => row.IsActive).OrderBy(row => row.EnglishName)
                        .Select(row => new { row.EnglishName, row.ArabicName, row.Governorate }).ToListAsync(ct)
                    : [];
                var published = lookup.Source is "catalog" or "overview"
                    ? await AgencyPackageAvailability.Published(db, DateTime.UtcNow).OrderBy(row => row.StartDate)
                        .Select(row => new { row.Title, Destination = row.Place.EnglishName, Arabic = row.Place.ArabicName,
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
                        Packages = published.Where(row => Match($"{row.Title} {row.Destination} {row.Arabic}")).Take(8)
                            .Select(row => new { row.Title, row.Destination, row.StartDate, row.EndDate, row.Audience, row.Capacity, row.CurrencyCode,
                                PricePerPerson = row.PriceMinorPerPerson / (decimal)Math.Pow(10, row.Digits) }),
                        SavedTripCount = savedTripCount, BookingCount = bookingCount, Trips = trips, Bookings = bookings
                    });
            case "Supplier":
                var service = await db.SupplierServices.Where(row => row.ServiceId == selected && row.SupplierId == owner)
                    .Select(row => new { row.Title, Details = row.Description.Substring(0, Math.Min(900, row.Description.Length)), row.Status,
                        Destination = row.Place.EnglishName, Category = row.Branch.EnglishName, row.PricingUnit, row.Capacity,
                        Price = row.PriceMinor / (decimal)Math.Pow(10, row.CurrencyCodeNavigation.MinorUnitDigits), row.CurrencyCode }).SingleOrDefaultAsync(ct);
                return service is null ? null : new Context("Help draft or improve the supplier's experience description. Avoid promising missing arrangements.", service);
            case "Agency":
                var package = await db.AgencyPackages.Where(row => row.PackageId == selected && row.AgencyId == owner)
                    .Select(row => new { row.Title, Details = row.Description.Substring(0, Math.Min(900, row.Description.Length)), row.Status,
                        Destination = row.Place.EnglishName, row.StartDate, row.EndDate, row.Audience, row.MeetingPoint, row.EndPoint,
                        Days = row.PackageDays.OrderBy(day => day.DayNumber).Take(12).Select(day => new { day.DayNumber, day.Title, day.HotelName, day.TransportDetails, day.Meals })
                    }).SingleOrDefaultAsync(ct);
                return package is null ? null : new Context("Suggest a revised day-by-day program or hotel search areas. Recorded hotels are just stored arrangements; never claim live room prices or availability.", package);
            case "Host":
                var request = await (from row in db.HostingRequests
                    join currency in db.Currencies on row.CurrencyCode equals currency.Code
                    where row.Id == selected && row.HostId == owner
                    select new { row.Dish, row.PartySize, row.StartsUtc, row.DietaryNotes,
                        Fee = row.FeeMinor / (decimal)Math.Pow(10, currency.MinorUnitDigits), row.CurrencyCode, row.Status }).SingleOrDefaultAsync(ct);
                return request is null ? null : new Context("Summarize this hosting request and draft a short reply for the host to review. Never decide for the host. Do not disclose private meeting details.", new
                {
                    request.Dish, request.PartySize,
                    JordanTime = TimeZoneInfo.ConvertTimeFromUtc(request.StartsUtc, Roamly.Web.Services.Hosting.HostingService.JordanTime),
                    request.DietaryNotes, request.Fee, request.CurrencyCode, request.Status
                });
            case "Admin":
                var review = await (from row in db.AccountReviews
                    join account in db.Accounts on row.AccountId equals account.AccountId
                    where row.Id == selected
                    select new { account.RoleCode, row.Status, row.ApplicationDetails, row.CreatedUtc,
                        HasBusinessRegistration = account.PartnerProfileAccount != null && account.PartnerProfileAccount.RegistrationNumber != null,
                        HasBusinessName = account.PartnerProfileAccount != null && account.PartnerProfileAccount.BusinessName != null })
                    .SingleOrDefaultAsync(ct);
                return review is null ? null : new Context("Summarize the application and identify available or missing fields. Do not recommend an approval or rejection or infer eligibility from missing data.", review);
            default: return null;
        }
    }
}
