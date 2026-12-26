using System.Text.RegularExpressions;

namespace Roamly.Web.Services.Hosting;

/// <summary>What a host tells suppliers about her table: dishes, days, how many guests, and a few words about her.</summary>
public sealed partial record HostDetails(IReadOnlyList<string> Dishes, IReadOnlyList<string> Days, int? Guests, string About)
{
    /// <summary>Areas besides her home one where she can cook.</summary>
    public IReadOnlyList<int> Places { get; init; } = [];

    public const int MaxGuests = 100, MaxAbout = 600, MaxDishes = 15;

    // The picture of each dish is one tile of the drawing on the Our Food page.
    public sealed record Dish(string English, string Arabic, int Slot);
    public static readonly IReadOnlyList<Dish> Known =
    [
        new("Mansaf", "منسف", 0), new("Maqluba", "مقلوبة", 1), new("Musakhan", "مسخّن", 4), new("Zarb", "زرب", 3),
        new("Rashoof", "رشوف", 2), new("Makmoura", "مكمورة", 9), new("Shish Barak", "شيش برك", 10), new("Galayet Bandora", "قلاية بندورة", 6),
        new("Falafel", "فلافل", 7), new("Hummus", "حمّص", 8), new("Knafeh", "كنافة", 5), new("Sesame Kaak", "كعك سمسم", 11)
    ];
    public static readonly IReadOnlyList<(string Code, string English, string Arabic)> Week =
    [
        ("Sat", "Saturday", "السبت"), ("Sun", "Sunday", "الأحد"), ("Mon", "Monday", "الاثنين"), ("Tue", "Tuesday", "الثلاثاء"),
        ("Wed", "Wednesday", "الأربعاء"), ("Thu", "Thursday", "الخميس"), ("Fri", "Friday", "الجمعة")
    ];

    public static Dish? Find(string name) => Known.FirstOrDefault(dish =>
        string.Equals(dish.English, name, StringComparison.OrdinalIgnoreCase) || dish.Arabic == name);

    /// <summary>Reads the profile columns. Profiles written before the days were chosen from a list keep their text as the description.</summary>
    public static HostDetails Read(string? dishes, string? notes)
    {
        var text = notes?.Trim() ?? "";
        List<string> days = [];
        int? guests = null;
        List<int> places = [];
        if (Facts().Match(text) is { Success: true } facts)
        {
            days = facts.Groups[1].Value.Split(',', StringSplitOptions.RemoveEmptyEntries).Where(code => Week.Any(day => day.Code == code)).ToList();
            guests = int.TryParse(facts.Groups[2].Value, out var count) ? count : null;
            places = facts.Groups[3].Value.Split(',', StringSplitOptions.RemoveEmptyEntries).Select(int.Parse).ToList();
            text = text[facts.Length..].Trim();
        }
        return new(Split(dishes), days, guests, text) { Places = places };
    }

    public static HostDetails From(IEnumerable<string>? dishes, string? otherDishes, IEnumerable<string>? days, int? guests, string? about) => new(
        Split(string.Join('\n', dishes ?? []) + "\n" + otherDishes),
        Week.Select(day => day.Code).Where(code => days?.Contains(code) == true).ToList(), guests, about?.Trim() ?? "");

    public bool IsValid => Dishes.Count is > 0 and <= MaxDishes && Dishes.All(dish => dish.Length <= 60) && About.Length <= MaxAbout && Guests is null or >= 1 and <= MaxGuests;
    public string DishText => string.Join('\n', Dishes);
    public string NoteText => $"[days={string.Join(',', Days)};guests={Guests}{(Places.Count > 0 ? ";places=" + string.Join(',', Places) : "")}]\n{About}".Trim();

    private static List<string> Split(string? text) => (text ?? "").Split(['\n', '\r', ',', '،'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
        .Select(name => Find(name)?.English ?? name).Distinct(StringComparer.OrdinalIgnoreCase).ToList();

    [GeneratedRegex(@"\A\[days=([A-Za-z,]*);guests=([0-9]*)(?:;places=([0-9]{1,9}(?:,[0-9]{1,9})*))?\]\s*")]
    private static partial Regex Facts();
}
