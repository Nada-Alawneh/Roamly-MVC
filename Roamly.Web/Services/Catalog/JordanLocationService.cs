using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Roamly.Web.Data;
using Roamly.Web.DTOs.Catalog;

namespace Roamly.Web.Services.Catalog;

public sealed class JordanLocationService(RoamlyDbContext database, IMemoryCache cache)
{
    // The list is the same for every visitor and rarely changes, so it is read once every ten minutes.
    // The read ignores a visitor who leaves the page early, because the next visitor needs the same result.
    public async Task<List<JordanPlaceDto>> ListAsync() => (await cache.GetOrCreateAsync("jordan-places", entry =>
    {
        entry.AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(10);
        return database.Places.AsNoTracking()
            .Where(place => place.IsActive)
            .OrderBy(place => place.PlaceId)
            .Select(place => new JordanPlaceDto(
                place.PlaceId, place.Slug, place.EnglishName, place.ArabicName, place.Governorate))
            .ToListAsync(CancellationToken.None);
    }))!;
}
