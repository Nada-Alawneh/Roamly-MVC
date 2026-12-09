using Microsoft.EntityFrameworkCore;
using Roamly.Web.Data;
using Roamly.Web.DTOs.Catalog;

namespace Roamly.Web.Services.Catalog;

public sealed class JordanLocationService(RoamlyDbContext database)
{
    public Task<List<JordanPlaceDto>> ListAsync(CancellationToken cancellationToken) =>
        database.Places.AsNoTracking()
            .Where(place => place.IsActive)
            .OrderBy(place => place.PlaceId)
            .Select(place => new JordanPlaceDto(
                place.PlaceId, place.Slug, place.EnglishName, place.ArabicName, place.Governorate))
            .ToListAsync(cancellationToken);
}
