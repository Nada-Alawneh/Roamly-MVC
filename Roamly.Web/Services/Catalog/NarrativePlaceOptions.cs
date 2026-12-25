using Microsoft.EntityFrameworkCore;
using Roamly.Web.Data;
using Roamly.Web.Data.Entities;

namespace Roamly.Web.Services.Catalog;

public static class NarrativePlaceOptions
{
    private static readonly string[] Names = ["Amman", "As-Salt", "Jerash", "Ajloun", "Irbid", "Umm Qais", "Madaba", "Dead Sea", "Karak", "Dana",
        "Petra", "Wadi Rum", "Aqaba", "Pella (Tabaqat Fahl)", "Azraq"];

    public static async Task<List<Place>> Load(RoamlyDbContext db, CancellationToken ct, params int[] retained)
    {
        var places = await db.Places.AsNoTracking().Where(row => row.IsActive &&
                (Names.Contains(row.EnglishName) || retained.Contains(row.PlaceId)))
            .OrderBy(row => row.EnglishName).ThenBy(row => row.PlaceId).ToListAsync(ct);
        return places.GroupBy(row => row.EnglishName, StringComparer.OrdinalIgnoreCase)
            .Select(group => group.FirstOrDefault(row => retained.Contains(row.PlaceId)) ?? group.First()).ToList();
    }
}
