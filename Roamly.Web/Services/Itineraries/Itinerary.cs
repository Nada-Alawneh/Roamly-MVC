using System.Globalization;

namespace Roamly.Web.Services.Itineraries;

// One day of a trip, stored in TripPlanDay.Details as short lines:
//   @area|petra            where the day happens
//   @travel|AMM|petra      a drive
//   @stop|petra-siq|M      a stop and its part of the day
//   @about|ar|...          what the AI wrote about the day, and its language
// Every other line is the traveler's own note. Plans saved before this format are notes only.
public sealed record ItineraryDay(string? AreaId, IReadOnlyList<ItineraryDay.Drive> Drives, IReadOnlyList<ItineraryDay.Visit> Visits, string Note,
    ItineraryDay.Text? About = null)
{
    public const string PartsOfDay = "MDAE";
    public const int NoteLimit = 1000;
    public const int AboutLimit = 320;
    private const int VisitLimit = 8;

    public sealed record Drive(string From, string To, int Minutes);
    public sealed record Visit(JordanStops.Stop Stop, char Time);
    public sealed record Text(string Language, string Value);

    public JordanStops.Area? Area => JordanStops.FindArea(AreaId);

    public static ItineraryDay Read(string? text)
    {
        string? area = null;
        List<Drive> drives = [];
        List<Visit> visits = [];
        List<string> note = [];
        Text? about = null;
        foreach (var line in (text ?? "").Split('\n').Select(line => line.Trim()))
        {
            var parts = line.Split('|');
            switch (parts[0])
            {
                case "@area" when parts.Length == 2:
                    area = JordanStops.FindArea(parts[1])?.Id;
                    break;
                case "@travel" when parts.Length == 3:
                    if (drives.Count < 2 && JordanRoads.Minutes(parts[1], parts[2]) is > 0 and int minutes) drives.Add(new(parts[1], parts[2], minutes));
                    break;
                case "@stop" when parts.Length == 3:
                    if (visits.Count < VisitLimit && JordanStops.Find(parts[1]) is { } stop && parts[2] is [var time] && PartsOfDay.Contains(time) &&
                        visits.All(visit => visit.Stop.Id != stop.Id)) visits.Add(new(stop, time));
                    break;
                case "@about" when parts.Length == 3:
                    if (parts[1] is "ar" or "en" && parts[2].Length is > 0 and <= AboutLimit) about = new(parts[1], parts[2]);
                    break;
                default:
                    note.Add(line);
                    break;
            }
        }
        return new(area, drives, visits.OrderBy(visit => PartsOfDay.IndexOf(visit.Time)).ToList(), string.Join('\n', note).Trim(), about);
    }

    public override string ToString() => string.Join('\n', new[] { AreaId is null ? null : $"@area|{AreaId}" }
        .Concat(Drives.Select(drive => $"@travel|{drive.From}|{drive.To}"))
        .Concat(Visits.Select(visit => $"@stop|{visit.Stop.Id}|{visit.Time}"))
        .Append(About is null ? null : $"@about|{About.Language}|{About.Value}")
        .Append(Note.Length == 0 ? null : Note).Where(line => line is not null));

    public static (string English, string Arabic) PlaceName(string id) =>
        JordanStops.FindArea(id) is { } area ? (area.English, area.Arabic) : JordanRoads.Airports.GetValueOrDefault(id, (id, id));

    public static (string English, string Arabic) TimeName(char time) => time switch
    {
        'M' => ("Morning", "الصبح"), 'D' => ("Midday", "الظهر"), 'A' => ("Afternoon", "العصر"), _ => ("Evening", "المسا")
    };

    // The Arabic pages show Arabic digits everywhere.
    public static string ArabicDigits(string text) => string.Concat(text.Select(c => c is >= '0' and <= '9' ? (char)('٠' + (c - '0')) : c));

    private static readonly CultureInfo Jordan = CultureInfo.GetCultureInfo("ar-JO");
    public static (string English, string Arabic) DateName(DateOnly date) =>
        (date.ToString("ddd, d MMM", CultureInfo.InvariantCulture), ArabicDigits(date.ToString("dddd، d MMMM", Jordan)));
    public static (string English, string Arabic) DateRange(DateOnly start, DateOnly end) => start == end
        ? (start.ToString("d MMM yyyy", CultureInfo.InvariantCulture), ArabicDigits(start.ToString("d MMMM yyyy", Jordan)))
        : ($"{start.ToString("d MMM", CultureInfo.InvariantCulture)} – {end.ToString("d MMM yyyy", CultureInfo.InvariantCulture)}",
            ArabicDigits($"{start.ToString("d MMMM", Jordan)} – {end.ToString("d MMMM yyyy", Jordan)}"));
    public static (string English, string Arabic) DayCount(int days) =>
        (days == 1 ? "1 day" : $"{days} days", days switch { 1 => "يوم واحد", 2 => "يومين", <= 10 => ArabicDigits($"{days} أيام"), _ => ArabicDigits($"{days} يوم") });
    public static (string English, string Arabic) TravelerCount(int people) =>
        (people == 1 ? "1 traveler" : $"{people} travelers", people switch { 1 => "مسافر واحد", 2 => "مسافرين", <= 10 => ArabicDigits($"{people} مسافرين"), _ => ArabicDigits($"{people} مسافر") });

    public static (string English, string Arabic) Duration(int minutes)
    {
        if (minutes < 60) return ($"{minutes} min", ArabicDigits($"{minutes} دقيقة"));
        var (hours, rest) = (minutes / 60, minutes % 60);
        var arabicHours = hours switch { 1 => "ساعة", 2 => "ساعتين", _ => ArabicDigits($"{hours} ساعات") };
        return rest == 0 ? ($"{hours} h", arabicHours) : ($"{hours} h {rest} min", ArabicDigits($"{arabicHours} و{rest} دقيقة"));
    }
}

public static class ItineraryBuilder
{
    public sealed record Request(string StartPoint, string Destination, int Days, string Pace, short[] Interests,
        bool EasyWalking = false, bool AvoidWater = false, string[]? Include = null, string[]? Picks = null);

    public const int LongDrive = 120;

    // Picks are the stops the AI chose for these travelers, best first. They lead, then stops that match the interests, then the
    // best-known ones nearby. Roads, times of day and walking limits are always decided here, never by the AI.
    // Long trips get rest days spread along the way, instead of many empty days at the end.
    public static List<ItineraryDay> Build(Request request)
    {
        List<ItineraryDay> plan = [];
        foreach (var restEvery in new[] { 0, 8, 7, 6, 5, 4, 3 })
        {
            plan = Build(request, restEvery);
            if (plan.TakeLast(3).Count(day => day.Visits.Count == 0 && day.Drives.Count == 0) == 0) break;
        }
        return plan;
    }

    // Moves one day to another area, keeps every other day, and works out the drives again.
    public static List<ItineraryDay> MoveDay(Request request, IReadOnlyList<ItineraryDay> days, int index, string area)
    {
        var used = days.Where((_, other) => other != index).SelectMany(day => day.Visits).Select(visit => visit.Stop.Id).ToHashSet();
        var open = Suitable(request).Where(stop => !used.Contains(stop.Id)).ToList();
        var moved = days.ToList();
        moved[index] = moved[index] with { AreaId = area };
        for (var i = 0; i < moved.Count; i++)
        {
            if (moved[i].AreaId is not { } here) continue;
            var previous = i == 0 ? request.StartPoint : moved[i - 1].AreaId ?? here;
            moved[i] = i == index ? PlanDay(request, open, previous, here, i + 1) with { Note = moved[i].Note }
                : moved[i] with { Drives = DrivesOn(request, previous, here, i + 1) };
        }
        return moved;
    }

    private static List<JordanStops.Stop> Suitable(Request request) =>
        JordanStops.All.Where(stop => !(request.EasyWalking && stop.Demanding) && !(request.AvoidWater && stop.Water)).ToList();

    private static List<ItineraryDay.Drive> DrivesOn(Request request, string previous, string area, int number)
    {
        List<ItineraryDay.Drive> drives = [];
        if (JordanRoads.Minutes(previous, area) is > 0 and int arrival) drives.Add(new(previous, area, arrival));
        if (number == request.Days && number > 1 && JordanRoads.Minutes(area, request.StartPoint) is > 0 and int home)
            drives.Add(new(area, request.StartPoint, home));
        return drives;
    }

    // Fills one day and takes its stops out of the open list.
    private static ItineraryDay PlanDay(Request request, List<JordanStops.Stop> open, string previous, string area, int number)
    {
        var drives = DrivesOn(request, previous, area, number);
        var available = request.Pace switch { "Relaxed" => "MA", "Active" => "MDAE", _ => "MAE" };
        var arrival = drives.FirstOrDefault(drive => drive.To == area);
        var home = drives.FirstOrDefault(drive => drive.From == area);
        if (arrival?.Minutes >= LongDrive) available = available.Replace("M", "").Replace("D", "");
        if (home is not null) available = available.Replace("E", "");
        if (home?.Minutes >= LongDrive && arrival is null) available = available.Replace("A", "");
        var tiring = drives.Any(drive => drive.Minutes >= LongDrive);
        int Score(JordanStops.Stop stop)
        {
            var pick = Array.IndexOf(request.Picks ?? [], stop.Id);
            return (pick < 0 ? 0 : 200 - pick) + (stop.Interests.Any(request.Interests.Contains) ? 100 : 0) + stop.Priority;
        }
        List<ItineraryDay.Visit> visits = [];
        foreach (var time in available)
        {
            var stop = open.Where(stop => stop.Area == area && stop.Times.Contains(time) && !(tiring && stop.Demanding) &&
                    (stop.After is null || open.All(other => other.Id != stop.After)))
                .OrderByDescending(Score).ThenBy(stop => stop.Times.IndexOf(time)).FirstOrDefault();
            if (stop is null) continue;
            visits.Add(new(stop, time));
            open.Remove(stop);
        }
        return new(area, drives, visits, "");
    }

    private static List<ItineraryDay> Build(Request request, int restEvery)
    {
        var open = Suitable(request);
        bool Matches(JordanStops.Stop stop) => stop.Interests.Any(request.Interests.Contains);
        bool WorthStaying(string area) => open.Count(stop => stop.Area == area && (request.Interests.Length == 0 || Matches(stop) || stop.Priority >= 8)) >= 2;

        List<ItineraryDay> days = [];
        var area = request.Destination;
        var previous = request.StartPoint;
        var visited = new HashSet<string> { area };
        var wanted = (request.Include ?? []).Where(id => id != area).ToList();
        for (var number = 1; number <= request.Days; number++)
        {
            if (restEvery > 0 && number > 1 && number < request.Days && number % restEvery == 0)
            {
                days.Add(new(area, [], [], ""));
                continue;
            }
            // Leave enough days for the places the traveler asked for by name.
            var makeRoom = wanted.Count > 0 && number > 1 && request.Days - number + 1 <= wanted.Count + (request.Days > 3 ? 1 : 0);
            // Do not start a new area on the last day while this one still has something to see.
            if (number > 1 && (makeRoom || !WorthStaying(area)) && (makeRoom || number < request.Days || open.All(stop => stop.Area != area)) && NextArea(area) is { } next)
            {
                area = next;
                visited.Add(area);
                wanted.Remove(area);
            }
            days.Add(PlanDay(request, open, previous, area, number));
            previous = area;
        }
        return days;

        string? NextArea(string from)
        {
            // Later in the trip, prefer areas on the way back.
            var progress = days.Count / (double)request.Days;
            return JordanStops.Areas.Where(row => wanted.Count > 0 ? wanted.Contains(row.Id) : !visited.Contains(row.Id) && WorthStaying(row.Id))
                .OrderBy(row => (JordanRoads.Minutes(from, row.Id) ?? 999) + progress * (JordanRoads.Minutes(row.Id, request.StartPoint) ?? 0)
                    - 10 * Math.Min(4, open.Count(stop => stop.Area == row.Id && Matches(stop))))
                .ThenBy(row => row.Id, StringComparer.Ordinal).Select(row => row.Id).FirstOrDefault();
        }
    }
}
