using Microsoft.EntityFrameworkCore;
using Roamly.Web.Data;
using Roamly.Web.Data.Entities;
using Roamly.Web.Services.Agreements;
using Roamly.Web.Services.Hosting;

namespace Roamly.Web.Services.Catalog;

/// <summary>
/// The one place that says how many seats an offer still has. A package and a cooking experience have one shared count; any other service
/// counts each day on its own. Confirmed bookings and bookings still inside their time to sign and pay hold their seats.
/// </summary>
public static class SeatAvailability
{
    /// <param name="Left">Seats left, or the seats of one day when Daily.</param>
    /// <param name="Group">The only group size it can be booked for, when it was arranged for one group.</param>
    /// <param name="Closed">No seats are held, but it was sold once and refunded, so its host or supplier arrangement is used.</param>
    /// <param name="Mine">This traveler already holds a booking on it.</param>
    /// <param name="Unsigned">The partners behind it have not both signed yet, so booking opens later.</param>
    public sealed record Seats(int Capacity, int Left, bool Daily, short? Group, bool Closed, bool Mine, bool Unsigned = false)
    {
        public bool Full => Closed || Unsigned || (!Daily && Left <= 0);
        private bool Soon => Unsigned && !Closed && (Daily || Left > 0);
        public string English => Closed ? "Booking closed" : Soon ? "Available soon" : Full ? "Sold out" : Daily ? $"{Capacity} each day" : Group is not null ? $"One group of {Group}" : $"{Left} of {Capacity}";
        public string Arabic => Closed ? "الحجز مسكّر" : Soon ? "قريبًا" : Full ? "خلصت المقاعد" : Daily ? $"{Capacity} كل يوم" : Group is not null ? $"مجموعة وحدة من {Group}" : $"{Left} من {Capacity}";
        /// <summary>Worth a badge on the card: only a few seats are left.</summary>
        public bool Few => !Full && !Daily && Group is null && Left <= 3 && Left < Capacity;
        public string FewEnglish => Left == 1 ? "Only 1 seat left" : $"Only {Left} seats left";
        public string FewArabic => Left == 1 ? "ضل مقعد واحد بس" : Left == 2 ? "ضل مقعدين بس" : $"ضل {Left} مقاعد بس";
    }

    public static IQueryable<Booking> Held(RoamlyDbContext db, DateTime now) => db.Bookings.AsNoTracking()
        .Where(row => row.Status == "Confirmed" || (row.Status == "PendingPayment" && row.PaymentExpiresUtc > now));

    public static async Task<Dictionary<Guid, Seats>> Packages(RoamlyDbContext db, IReadOnlyCollection<Guid> ids, Guid? traveler, CancellationToken ct)
    {
        if (ids.Count == 0) return [];
        var capacity = await db.AgencyPackages.AsNoTracking().Where(row => ids.Contains(row.PackageId) && row.Capacity != null)
            .Select(row => new { row.PackageId, Capacity = row.Capacity!.Value }).ToListAsync(ct);
        var held = await Held(db, DateTime.UtcNow).Where(row => row.PackageId != null && ids.Contains(row.PackageId.Value))
            .Select(row => new { Id = row.PackageId!.Value, row.PartySize, row.TravelerId }).ToListAsync(ct);
        var activities = await db.CoordinationRequests.AsNoTracking().Where(row => ids.Contains(row.PackageId) && row.Status == "Confirmed" && !row.PerPerson)
            .Select(row => new { row.PackageId, row.RequestId, row.ServiceId, row.GroupSize }).ToListAsync(ct);
        var services = activities.Where(row => row.ServiceId != null).Select(row => row.ServiceId!.Value).Distinct().ToArray();
        var hosts = await db.HostingRequests.AsNoTracking().Where(row => row.ServiceId != null && services.Contains(row.ServiceId.Value) && row.Status == "Accepted")
            .Select(row => new { row.Id, ServiceId = row.ServiceId!.Value }).ToListAsync(ct);
        var used = await Used(db, activities.Select(row => $"activity:{row.RequestId:N}").Concat(hosts.Select(row => $"host:{row.Id:N}")), ct);
        var unsigned = await PartnerSignatures.UnsignedPackages(db, ids, ct);
        return capacity.ToDictionary(row => row.PackageId, row =>
        {
            var mine = held.Where(item => item.Id == row.PackageId).ToList();
            var own = activities.Where(item => item.PackageId == row.PackageId).ToList();
            var taken = mine.Sum(item => (int)item.PartySize);
            short? group = own.Count == 0 ? null : own[0].GroupSize;
            var left = group is null ? row.Capacity - taken : taken == 0 ? group.Value : 0;
            var closed = taken == 0 && own.Any(item => used.Contains($"activity:{item.RequestId:N}") ||
                hosts.Any(host => host.ServiceId == item.ServiceId && used.Contains($"host:{host.Id:N}")));
            return new Seats(row.Capacity, Math.Max(0, left), false, group, closed, traveler != null && mine.Any(item => item.TravelerId == traveler), unsigned.Contains(row.PackageId));
        });
    }

    public static async Task<Dictionary<Guid, Seats>> Services(RoamlyDbContext db, IReadOnlyCollection<Guid> ids, Guid? traveler, CancellationToken ct)
    {
        if (ids.Count == 0) return [];
        var capacity = await db.SupplierServices.AsNoTracking().Where(row => ids.Contains(row.ServiceId) && row.Capacity != null)
            .Select(row => new { row.ServiceId, Capacity = row.Capacity!.Value }).ToListAsync(ct);
        var hosted = await db.HostingRequests.AsNoTracking().Where(row => row.ServiceId != null && ids.Contains(row.ServiceId.Value) && row.Status == "Accepted")
            .Select(row => new { row.Id, ServiceId = row.ServiceId!.Value, row.PartySize }).ToListAsync(ct);
        var hostedIds = hosted.Select(row => row.ServiceId).ToArray();
        var held = await Held(db, DateTime.UtcNow).Where(row => row.ServiceId != null && hostedIds.Contains(row.ServiceId.Value))
            .Select(row => new { Id = row.ServiceId!.Value, row.TravelerId }).ToListAsync(ct);
        var used = await Used(db, hosted.Select(row => $"host:{row.Id:N}"), ct);
        var unsigned = await PartnerSignatures.UnsignedServices(db, ids, ct);
        return capacity.ToDictionary(row => row.ServiceId, row =>
        {
            if (hosted.FirstOrDefault(item => item.ServiceId == row.ServiceId) is not { } host)
                return new Seats(row.Capacity, row.Capacity, true, null, false, false);
            var bookings = held.Where(item => item.Id == row.ServiceId).ToList();
            return new Seats(row.Capacity, bookings.Count == 0 ? host.PartySize : 0, false, host.PartySize,
                bookings.Count == 0 && used.Contains($"host:{host.Id:N}"), traveler != null && bookings.Any(item => item.TravelerId == traveler), unsigned.Contains(row.ServiceId));
        });
    }

    /// <summary>Seats already held on each coming day of a service that counts by day.</summary>
    public static async Task<Dictionary<DateOnly, int>> TakenByDay(RoamlyDbContext db, Guid serviceId, CancellationToken ct)
    {
        var now = DateTime.UtcNow;
        var today = DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(now, HostingService.JordanTime));
        return await Held(db, now).Where(row => row.ServiceId == serviceId && row.ServiceDate >= today)
            .GroupBy(row => row.ServiceDate).Select(group => new { group.Key, Taken = group.Sum(row => (int)row.PartySize) })
            .ToDictionaryAsync(row => row.Key, row => row.Taken, ct);
    }

    /// <summary>Published packages and cooking experiences that cannot be booked now, so nothing recommends them.</summary>
    public static async Task<HashSet<Guid>> FullOffers(RoamlyDbContext db, CancellationToken ct)
    {
        var packages = await AgencyPackageAvailability.Published(db, DateTime.UtcNow).Select(row => row.PackageId).ToListAsync(ct);
        var services = await db.HostingRequests.Where(row => row.ServiceId != null && row.Status == "Accepted" && row.StartsUtc > DateTime.UtcNow)
            .Select(row => row.ServiceId!.Value).Distinct().ToListAsync(ct);
        var all = await Packages(db, packages, null, ct);
        foreach (var (id, seats) in await Services(db, services, null, ct)) all[id] = seats;
        return all.Where(row => row.Value.Full).Select(row => row.Key).ToHashSet();
    }

    private static async Task<HashSet<string>> Used(RoamlyDbContext db, IEnumerable<string> keys, CancellationToken ct)
    {
        var wanted = keys.Distinct().ToArray();
        return wanted.Length == 0 ? [] : (await db.BookingPayouts.Where(row => wanted.Contains(row.TransferKey)).Select(row => row.TransferKey).ToListAsync(ct)).ToHashSet();
    }
}
