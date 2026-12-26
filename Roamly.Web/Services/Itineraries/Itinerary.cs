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

    /// <summary>Where the trip goes, in its own order: every place when they are few, otherwise the first two and how many more.</summary>
    public static (string English, string Arabic)? PlacesName(IEnumerable<ItineraryDay> days)
    {
        var areas = days.Select(day => day.Area).OfType<JordanStops.Area>().Distinct().ToList();
        if (areas.Count == 0) return null;
        if (areas.Count == 1) return (areas[0].English, areas[0].Arabic);
        if (areas.Count <= 3) return (string.Join(", ", areas.SkipLast(1).Select(area => area.English)) + " and " + areas[^1].English, string.Join(" و", areas.Select(area => area.Arabic)));
        var more = areas.Count - 2;
        return ($"{areas[0].English}, {areas[1].English} and {more} more places",
            $"{areas[0].Arabic} و{areas[1].Arabic} و" + ArabicDigits(more switch { 2 => "مكانين كمان", <= 10 => $"{more} أماكن كمان", _ => $"{more} مكان كمان" }));
    }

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
    public sealed record Request(string StartPoint, string[] Destinations, int Days, string Pace, short[] Interests,
        bool EasyWalking = false, bool AvoidWater = false, string[]? Picks = null);

    public const int LongDrive = 120;

    // The trip stays in the places the traveler chose, in the order of the road. Picks are the stops the AI chose inside them, best
    // first. They lead, then stops that match the interests, then the best-known ones. Roads, times of day and walking limits are
    // always decided here, never by the AI. A place with fewer stops than its days gets shorter days, then free ones.
    public static List<ItineraryDay> Build(Request request)
    {
        var route = Route(request.StartPoint, request.Destinations);
        // Every place gets a day. Each day that is left goes where it adds the most, such as a place reached late after a long drive.
        var stay = route.ToDictionary(area => area, _ => 1);
        for (var day = route.Count; day < request.Days; day++)
        {
            var best = route.OrderByDescending(area => Worth(request, Fill(request, route, new(stay) { [area] = stay[area] + 1 }))).ThenBy(area => stay[area]).First();
            stay[best]++;
        }
        return Fill(request, route, stay);
    }

    private static List<ItineraryDay> Fill(Request request, List<string> route, Dictionary<string, int> stay)
    {
        request = request with { Days = stay.Values.Sum() };
        var open = Suitable(request);
        List<ItineraryDay> days = [];
        var previous = request.StartPoint;
        foreach (var area in route)
            for (var left = stay[area]; left > 0; left--)
            {
                var limit = Math.Max(1, (int)Math.Ceiling(open.Count(stop => stop.Area == area) / (double)left));
                days.Add(PlanDay(request, open, previous, area, days.Count + 1, limit));
                previous = area;
            }
        return days;
    }

    private static int Worth(Request request, List<ItineraryDay> days) => days.SelectMany(day => day.Visits).Sum(visit => visit.Stop.Priority +
        (visit.Stop.Interests.Any(request.Interests.Contains) ? 5 : 0) + (request.Picks?.Contains(visit.Stop.Id) == true ? 5 : 0));

    private static int StopsADay(Request request) => request.Pace switch { "Relaxed" => 2, "Active" => 4, _ => 3 };

    // The shortest way through all the places and back to the start: the nearest next one first, then any stretch that is shorter when turned around.
    private static List<string> Route(string start, IEnumerable<string> places)
    {
        int Drive(string from, string to) => JordanRoads.Minutes(from, to) ?? 999;
        var left = places.Distinct().ToList();
        List<string> route = [];
        while (left.Count > 0)
        {
            var next = left.OrderBy(place => Drive(route.LastOrDefault() ?? start, place)).ThenBy(place => place, StringComparer.Ordinal).First();
            route.Add(next);
            left.Remove(next);
        }
        for (var better = true; better;)
        {
            better = false;
            for (var i = 0; i < route.Count; i++)
                for (var j = i + 1; j < route.Count; j++)
                {
                    var (before, after) = (i == 0 ? start : route[i - 1], j == route.Count - 1 ? start : route[j + 1]);
                    if (Drive(before, route[j]) + Drive(route[i], after) >= Drive(before, route[i]) + Drive(route[j], after)) continue;
                    route.Reverse(i, j - i + 1);
                    better = true;
                }
        }
        return route;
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
            moved[i] = i == index ? PlanDay(request, open, previous, here, i + 1, StopsADay(request)) with { Note = moved[i].Note }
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
    private static ItineraryDay PlanDay(Request request, List<JordanStops.Stop> open, string previous, string area, int number, int limit)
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
            if (visits.Count == limit) break;
        }
        return new(area, drives, visits, "");
    }
}
