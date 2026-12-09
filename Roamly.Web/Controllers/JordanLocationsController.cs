using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using Roamly.Web.DTOs.Catalog;
using Roamly.Web.Services.Catalog;

namespace Roamly.Web.Controllers;

public sealed class JordanLocationsController(JordanLocationService locations) : ControllerBase
{
    private static readonly IReadOnlyDictionary<string, string> GovernorateNames =
        new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            ["Ajloun"] = "عجلون",
            ["Amman"] = "عمّان",
            ["Aqaba"] = "العقبة",
            ["Balqa"] = "البلقاء",
            ["Irbid"] = "إربد",
            ["Jerash"] = "جرش",
            ["Karak"] = "الكرك",
            ["Ma'an"] = "معان",
            ["Madaba"] = "مادبا",
            ["Mafraq"] = "المفرق",
            ["Tafilah"] = "الطفيلة",
            ["Zarqa"] = "الزرقاء"
        };

    [HttpGet("/api/catalog/jordan-locations")]
    public Task<List<JordanPlaceDto>> List(CancellationToken cancellationToken) =>
        locations.ListAsync(cancellationToken);

    // Preserve the existing bilingual picker format and script URL.
    [HttpGet("/shared/js/jordan-locations.js")]
    public async Task<IActionResult> PickerScript(CancellationToken cancellationToken)
    {
        var places = await locations.ListAsync(cancellationToken);
        var groups = places
            .Where(place => place.Governorate is not null)
            .GroupBy(place => place.Governorate!)
            .Select(group => new object[]
            {
                group.Key,
                GovernorateNames.GetValueOrDefault(group.Key, group.Key),
                group.Select(place => new[] { place.EnglishName, place.ArabicName })
            });

        return Content("window.RoamlyJordanLocations = " + JsonSerializer.Serialize(groups) + ";",
            "application/javascript; charset=utf-8");
    }
}
