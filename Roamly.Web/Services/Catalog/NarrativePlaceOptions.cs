using Microsoft.EntityFrameworkCore;
using Roamly.Web.Data;
using Roamly.Web.Data.Entities;

namespace Roamly.Web.Services.Catalog;

public static class NarrativePlaceOptions
{
    public static async Task<List<Place>> Load(RoamlyDbContext db, CancellationToken ct, params int[] retained)
    {
        var names = NarrativeOfferIdeas.PrimaryPlaces;
        var places = await db.Places.AsNoTracking().Where(row => row.IsActive &&
                (names.Contains(row.EnglishName) || retained.Contains(row.PlaceId)))
            .OrderBy(row => row.EnglishName).ThenBy(row => row.PlaceId).ToListAsync(ct);
        return places.GroupBy(row => row.EnglishName, StringComparer.OrdinalIgnoreCase)
            .Select(group => group.FirstOrDefault(row => retained.Contains(row.PlaceId)) ?? group.First()).ToList();
    }
}
