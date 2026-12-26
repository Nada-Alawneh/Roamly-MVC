using System.Globalization;

namespace Roamly.Web.Services.Dashboards;

/// <summary>One dashboard page. Every role fills the same parts from its own records, and each fact appears once.</summary>
public sealed record DashboardBoard(string Title, string? Name, string Path, DashboardPeriod Period, IReadOnlyList<DashboardBoard.Waiting> Tasks,
    IReadOnlyList<DashboardBoard.Figure> Figures, DashboardBoard.Timeline Trend,
    IReadOnlyList<DashboardBoard.Ranking> Rankings)
{
    /// <summary>Where the work stands now, stop by stop, like a route.</summary>
    public required Route Journey { get; init; }
    public Calendar? Coming { get; init; }
    /// <summary>Seats of the packages that leave next, drawn as a cabin.</summary>
    public IReadOnlyList<Cabin>? Cabins { get; init; }
    public IReadOnlyList<Pin>? Pins { get; init; }

    public sealed record Stop(string Label, int Count, string Icon);
    public sealed record Route(string Title, string Link, IReadOnlyList<Stop> Stops);
    public sealed record Cabin(Name2 Name, DateOnly Date, int Booked, int Capacity, string Link);
    /// <summary>An area on the Jordan map: how many offers it has, and what was booked there in the period.</summary>
    public sealed record Pin(Name2 Name, double X, double Y, int Offers, decimal Booked);

    /// <summary>Text people wrote, with its Arabic version when there is one. Site wording is translated by the page instead.</summary>
    public sealed record Name2(string English, string? Arabic = null);
    /// <summary>Something that needs this account's action now.</summary>
    public sealed record Waiting(string Label, Name2? Subject, string? Party, int? Count, string Link, string Action);
    /// <summary>A headline number. Previous is the same length of time just before, when a comparison makes sense.</summary>
    public sealed record Figure(string Label, decimal Value, string? Unit, decimal? Previous, string Link, IReadOnlyList<(decimal Value, string Unit)>? More = null);
    public sealed record Timeline(string Title, string Empty, string? Unit, IReadOnlyList<decimal> Values);
    public sealed record Row(Name2 Name, decimal Value);
    public sealed record Ranking(string Title, string? Unit, IReadOnlyList<Row> Rows);
    public sealed record Visit(Name2 Subject, string Party, DateOnly Date, int People, string Link);
    /// <summary>Five weeks from the start of this one, with the guests of each day, and the next visits by name.</summary>
    public sealed record Calendar(string Title, string Empty, DateOnly Today, IReadOnlyList<Visit> Visits)
    {
        public const int Days = 35;
        public DateOnly First { get; } = Today.AddDays(-(int)Today.DayOfWeek);
    }

    /// <summary>The same board with its dinar amounts read in the currency the visitor chose.</summary>
    public DashboardBoard In(Display.ExchangeRates.Choice choice)
    {
        if (choice.Rate is not decimal rate || choice.Code == Display.ExchangeRates.Home) return this;
        bool Dinars(string? unit) => unit == Display.ExchangeRates.Home;
        decimal Money(decimal value) => Math.Round(value * rate, rate >= 50 ? 0 : 2);
        return this with
        {
            Figures = Figures.Select(row => !Dinars(row.Unit) ? row
                : row with { Value = Money(row.Value), Previous = row.Previous is decimal previous ? Money(previous) : null, Unit = choice.Code }).ToList(),
            Trend = Dinars(Trend.Unit) ? Trend with { Values = Trend.Values.Select(Money).ToList(), Unit = choice.Code } : Trend,
            Rankings = Rankings.Select(row => !Dinars(row.Unit) ? row : row with
            {
                Rows = row.Rows.Select(part => part with { Value = Money(part.Value) }).ToList(), Unit = choice.Code
            }).ToList(),
            Pins = Pins?.Select(row => row with { Booked = Money(row.Booked) }).ToList()
        };
    }

    public static string Number(decimal value) => value.ToString("#,##0.###", CultureInfo.InvariantCulture);

    /// <summary>Round axis values from zero to just above the largest one.</summary>
    public static IReadOnlyList<decimal> Axis(decimal largest, bool whole)
    {
        if (largest <= 0) return [0];
        var rough = (double)largest / 4;
        var size = Math.Pow(10, Math.Floor(Math.Log10(rough)));
        var step = (decimal)(size * new[] { 1d, 2, 5, 10 }.First(factor => factor * size >= rough * .9999));
        if (whole) step = Math.Max(1, Math.Ceiling(step));
        var ticks = new List<decimal> { 0 };
        while (ticks[^1] < largest) ticks.Add(ticks[^1] + step);
        return ticks;
    }
}

/// <summary>The time range chosen on a dashboard, split into days or months of Jordan time.</summary>
public sealed class DashboardPeriod
{
    public sealed record Slot(DateOnly Start, string English, string Arabic, string FullEnglish, string FullArabic);
    private static readonly string[] Months = ["كانون ٢", "شباط", "آذار", "نيسان", "أيار", "حزيران", "تموز", "آب", "أيلول", "تشرين ١", "تشرين ٢", "كانون ١"];

    public string Key { get; }
    public DateTime StartUtc { get; }
    public DateTime PreviousStartUtc { get; }
    public IReadOnlyList<Slot> Slots { get; }
    private readonly bool daily;
    private readonly TimeZoneInfo zone;

    public DashboardPeriod(string? range, DateTime nowUtc, TimeZoneInfo zone)
    {
        this.zone = zone;
        Key = range is "30d" or "12m" ? range : "6m";
        daily = Key == "30d";
        var today = DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(nowUtc, zone));
        var month = new DateOnly(today.Year, today.Month, 1);
        var count = Key switch { "30d" => 30, "12m" => 12, _ => 6 };
        Slots = Enumerable.Range(0, count).Select(index => daily ? Day(today.AddDays(index - count + 1)) : Month(month.AddMonths(index - count + 1))).ToList();
        StartUtc = TimeZoneInfo.ConvertTimeToUtc(Slots[0].Start.ToDateTime(TimeOnly.MinValue), zone);
        // The same length of time just before, so a running month is not compared with a full one.
        PreviousStartUtc = StartUtc - (nowUtc - StartUtc);
    }

    public IReadOnlyList<decimal> Spread(IEnumerable<(DateTime Utc, decimal Value)> rows)
    {
        var values = new decimal[Slots.Count];
        foreach (var (utc, value) in rows)
        {
            var day = DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(utc, DateTimeKind.Utc), zone));
            var index = daily ? day.DayNumber - Slots[0].Start.DayNumber : (day.Year - Slots[0].Start.Year) * 12 + day.Month - Slots[0].Start.Month;
            if (index >= 0 && index < values.Length) values[index] += value;
        }
        return values;
    }

    private static Slot Day(DateOnly day)
    {
        var english = day.ToString("d MMM", CultureInfo.InvariantCulture);
        var arabic = Itineraries.ItineraryDay.ArabicDigits($"{day.Day}/{day.Month}");
        return new(day, english, arabic, english, arabic);
    }

    private static Slot Month(DateOnly month) => new(month, month.ToString("MMM", CultureInfo.InvariantCulture), Months[month.Month - 1],
        month.ToString("MMM yyyy", CultureInfo.InvariantCulture), Itineraries.ItineraryDay.ArabicDigits($"{Months[month.Month - 1]} {month.Year}"));
}
