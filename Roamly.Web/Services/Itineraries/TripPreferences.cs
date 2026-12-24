using System.Text.Encodings.Web;
using System.Text.Json;

namespace Roamly.Web.Services.Itineraries;

// What the traveler told us, kept in TripPlan.Preferences (1200 characters). Older plans hold only the pace.
public sealed record TripPreferences(string? Pace, string? With = null, bool EasyWalking = false, bool AvoidWater = false,
    string? Note = null)
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerOptions.Web) { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

    public static string[] Companions { get; } = ["Alone", "Couple", "Family", "Friends"];

    public static TripPreferences Read(string? text)
    {
        if (text?.StartsWith('{') != true) return new(text);
        try { return JsonSerializer.Deserialize<TripPreferences>(text, Json) ?? new(null as string); }
        catch (JsonException) { return new(null as string); }
    }

    public override string ToString() => JsonSerializer.Serialize(this, Json);
}
