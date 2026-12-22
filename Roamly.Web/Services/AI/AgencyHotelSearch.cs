using System.Net.Http.Json;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace Roamly.Web.Services.AI;

public sealed class AgencyHotelSearch(HttpClient client, IConfiguration settings, ILogger<AgencyHotelSearch> logger)
{
    public sealed record Hotel(string Name, string? Address, double Latitude, double Longitude, double? Rating,
        string MapsUrl, string PricesUrl, Attribution[] Attributions);
    public sealed record Attribution(string Provider, string? ProviderUri);
    private sealed record Coordinates(double Latitude, double Longitude);
    private sealed record DisplayName(string Text);
    private sealed record Place(string Id, DisplayName? DisplayName, string? FormattedAddress, Coordinates? Location,
        double? Rating, Attribution[]? Attributions);
    private sealed record SearchResponse(Place[]? Places);

    public static bool IsHotelQuestion(string text) =>
        Regex.IsMatch(text, @"\b(?:hotels?|lodging|resorts?)\b|فندق|فنادق|اوتيلات|أوتيلات|هوتيلات",
            RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

    public static bool IsSearchRequest(string text) =>
        Regex.IsMatch(text, @"\b(?:find|search|near|nearby|show|look up)\b|لاق|دور|دوّر|ابحث|قريب|جنب|حول",
            RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

    public async Task<IReadOnlyList<Hotel>?> FindAsync(string query, string language, CancellationToken ct)
    {
        var key = settings["GoogleMaps:PlacesKey"];
        if (string.IsNullOrWhiteSpace(key)) return null;

        using var request = new HttpRequestMessage(HttpMethod.Post, "https://places.googleapis.com/v1/places:searchText");
        request.Headers.Add("X-Goog-Api-Key", key);
        request.Headers.Add("X-Goog-FieldMask",
            "places.id,places.displayName,places.formattedAddress,places.location,places.rating,places.attributions");
        request.Content = JsonContent.Create(new
        {
            textQuery = IsHotelQuestion(query) ? query : (language == "ar" ? $"فنادق في {query}" : $"Hotels in {query}"),
            includedType = "lodging",
            languageCode = language,
            pageSize = 8
        });
        try
        {
            using var response = await client.SendAsync(request, ct);
            if (!response.IsSuccessStatusCode)
            {
                logger.LogWarning("Google Places returned HTTP {Status} for agency hotel search.", (int)response.StatusCode);
                return null;
            }

            var result = await response.Content.ReadFromJsonAsync<SearchResponse>(cancellationToken: ct);
            return (result?.Places ?? []).Where(place => place.Location is not null &&
                    !string.IsNullOrWhiteSpace(place.Id) && !string.IsNullOrWhiteSpace(place.DisplayName?.Text))
                .Select(place =>
                {
                    var name = place.DisplayName!.Text;
                    var qualifiedName = $"{name} {place.FormattedAddress}".TrimEnd();
                    var priceSearch = language == "ar" ? $"أسعار وحجز {qualifiedName}" : $"{qualifiedName} hotel rates and booking";
                    return new Hotel(name, place.FormattedAddress, place.Location!.Latitude, place.Location.Longitude, place.Rating,
                        $"https://www.google.com/maps/search/?api=1&query={Uri.EscapeDataString(qualifiedName)}&query_place_id={Uri.EscapeDataString(place.Id)}",
                        $"https://www.google.com/search?q={Uri.EscapeDataString(priceSearch)}&hl={language}",
                        place.Attributions ?? []);
                }).ToArray();
        }
        catch (Exception ex) when (ex is HttpRequestException or JsonException ||
            (ex is OperationCanceledException && !ct.IsCancellationRequested))
        {
            logger.LogWarning("Google Places hotel search could not be completed ({ErrorType}).", ex.GetType().Name);
            return null;
        }
    }
}
