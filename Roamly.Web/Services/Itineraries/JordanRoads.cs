namespace Roamly.Web.Services.Itineraries;

// Approximate driving minutes between areas, for planning only. The pages always show them as approximate.
public static class JordanRoads
{
    public static readonly IReadOnlyDictionary<string, (string English, string Arabic)> Airports =
        new Dictionary<string, (string, string)>
        {
            ["AMM"] = ("Queen Alia International Airport", "مطار الملكة علياء الدولي"),
            ["ADJ"] = ("Amman City Airport (Marka)", "مطار مدينة عمّان (ماركا)"),
            ["AQJ"] = ("King Hussein International Airport – Aqaba", "مطار الملك الحسين الدولي – العقبة")
        };

    private static readonly (string From, string To, int Minutes)[] Roads =
    [
        ("amman", "salt", 45), ("amman", "jerash", 60), ("amman", "ajloun", 90), ("amman", "irbid", 90), ("amman", "madaba", 45),
        ("amman", "dead-sea", 60), ("amman", "azraq", 90), ("amman", "karak", 120), ("amman", "dana", 165), ("amman", "petra", 180),
        ("amman", "wadi-rum", 240), ("amman", "aqaba", 240), ("salt", "dead-sea", 60), ("salt", "jerash", 60), ("salt", "ajloun", 75),
        ("jerash", "ajloun", 30), ("jerash", "irbid", 45), ("ajloun", "irbid", 45), ("ajloun", "pella", 45), ("irbid", "umm-qais", 45),
        ("irbid", "pella", 45), ("umm-qais", "pella", 60), ("madaba", "dead-sea", 45), ("madaba", "karak", 105), ("dead-sea", "karak", 90),
        ("dead-sea", "petra", 195), ("karak", "dana", 90), ("dana", "petra", 60), ("dana", "wadi-rum", 150), ("dana", "aqaba", 165),
        ("petra", "wadi-rum", 105), ("petra", "aqaba", 120), ("wadi-rum", "aqaba", 60),
        ("AMM", "amman", 45), ("AMM", "madaba", 30), ("AMM", "dead-sea", 60), ("AMM", "azraq", 90), ("AMM", "karak", 90),
        ("AMM", "dana", 135), ("AMM", "petra", 165), ("AMM", "wadi-rum", 210), ("AMM", "aqaba", 210),
        ("ADJ", "amman", 15), ("AQJ", "aqaba", 15), ("AQJ", "wadi-rum", 60)
    ];

    private static readonly Dictionary<(string, string), int> Shortest = Build();

    // Zero when both ends are the same place, null when either end is unknown.
    public static int? Minutes(string? from, string? to) =>
        from is null || to is null ? null : Shortest.TryGetValue((from, to), out var minutes) ? minutes : null;

    private static Dictionary<(string, string), int> Build()
    {
        var points = Roads.SelectMany(road => new[] { road.From, road.To }).Distinct().ToArray();
        var result = points.ToDictionary(point => (point, point), _ => 0);
        foreach (var (from, to, minutes) in Roads) result[(from, to)] = result[(to, from)] = minutes;
        foreach (var middle in points)
            foreach (var from in points)
                foreach (var to in points)
                    if (result.TryGetValue((from, middle), out var first) && result.TryGetValue((middle, to), out var second) &&
                        (!result.TryGetValue((from, to), out var known) || first + second < known))
                        result[(from, to)] = first + second;
        return result;
    }
}
