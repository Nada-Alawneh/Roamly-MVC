using Microsoft.EntityFrameworkCore;
using Roamly.Web.Data;
using Roamly.Web.Data.Entities;

namespace Roamly.Web.Services.Catalog;

public static class PublishedPackageCatalog
{
    public sealed record ActivityText(string English, string? Arabic);
    public sealed record PublicDay(short Number, string Title, string Details, string? Place, string? ArabicPlace, string? Transport,
        string? Meals, string? Hotel, IReadOnlyList<ActivityText> Activities, string? TitleArabic,
        string? DetailsArabic, string? TransportArabic, string? MealsArabic);
    public sealed record PublicPackage(Guid Id, string Title, string Description, string Agency, string Place, string ArabicPlace, DateOnly Start, DateOnly End,
        short Capacity, string Audience, long PriceMinor, string Currency, byte Digits, string Pickup, string Dropoff, IReadOnlyList<PublicDay> Days, IReadOnlyList<PackageMedia> Media,
        string? TitleArabic, string? DescriptionArabic, string? PickupArabic, string? DropoffArabic, string? Governorate);
    public sealed record PackageMedia(string Kind, string Url);

    public static async Task<List<PublicPackage>> LoadAsync(RoamlyDbContext db, IQueryable<AgencyPackage> catalog, CancellationToken ct)
    {
        var packages = await catalog.OrderBy(row => row.StartDate).ThenBy(row => row.Title)
            .Select(row => new { row.PackageId, row.Title, row.Description, Agency = row.Agency.BusinessName, Place = row.Place.EnglishName, ArabicPlace = row.Place.ArabicName,
                row.StartDate, row.EndDate, row.Capacity, row.Audience, row.PriceMinor, row.CurrencyCode,
                Digits = row.CurrencyCodeNavigation.MinorUnitDigits, row.MeetingPoint, row.EndPoint,
                row.TitleArabic, row.DescriptionArabic, row.PickupArabic, row.DropoffArabic, row.Place.Governorate }).ToListAsync(ct);
        if (packages.Count == 0) return [];
        var ids = packages.Select(row => row.PackageId).ToArray();
        var days = await (from day in db.PackageDays.AsNoTracking()
            join place in db.Places on day.DestinationId equals place.PlaceId into locations
            from place in locations.DefaultIfEmpty()
            where ids.Contains(day.PackageId)
            orderby day.DayNumber
            select new { day.PackageId, day.DayNumber, day.Title, day.Details,
                Place = place == null ? null : place.EnglishName, ArabicPlace = place == null ? null : place.ArabicName,
                day.TransportDetails, day.Meals, day.HotelName, day.TitleArabic, day.DetailsArabic, day.TransportArabic, day.MealsArabic }).ToListAsync(ct);
        var activities = await db.CoordinationRequests.AsNoTracking().Where(row => ids.Contains(row.PackageId) && row.Status == "Confirmed")
            .OrderBy(row => row.ActivityLocalTime).Select(row => new { row.PackageId, row.AttachedDayNumber, row.Activity, row.ActivityArabic }).ToListAsync(ct);
        var media = await db.OfferMedia.AsNoTracking().Where(row => row.PackageId != null && ids.Contains(row.PackageId.Value))
            .OrderBy(row => row.SortOrder).Select(row => new { row.PackageId, row.MediaKind, row.StorageKey }).ToListAsync(ct);
        return packages.Select(row => new PublicPackage(row.PackageId, row.Title, row.Description, row.Agency, row.Place, row.ArabicPlace,
            row.StartDate!.Value, row.EndDate!.Value, row.Capacity!.Value, row.Audience!, row.PriceMinor, row.CurrencyCode, row.Digits,
            row.MeetingPoint!, row.EndPoint!, days.Where(day => day.PackageId == row.PackageId)
                .Select(day => new PublicDay(day.DayNumber, day.Title, day.Details, day.Place, day.ArabicPlace, day.TransportDetails, day.Meals, day.HotelName,
                    activities.Where(activity => activity.PackageId == row.PackageId && activity.AttachedDayNumber == day.DayNumber)
                        .Select(activity => new ActivityText(activity.Activity, activity.ActivityArabic)).ToList(),
                    day.TitleArabic, day.DetailsArabic, day.TransportArabic, day.MealsArabic)).ToList(),
            media.Where(item => item.PackageId == row.PackageId).Select(item => new PackageMedia(item.MediaKind, item.StorageKey)).ToList(),
            row.TitleArabic, row.DescriptionArabic, row.PickupArabic, row.DropoffArabic, row.Governorate)).ToList();
    }
}
