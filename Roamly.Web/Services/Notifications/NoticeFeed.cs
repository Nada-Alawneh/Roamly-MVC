using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Roamly.Web.Data;
using Roamly.Web.Data.Entities;
using Roamly.Web.Services.Catalog;
using Roamly.Web.Services.Hosting;

namespace Roamly.Web.Services.Notifications;

/// <summary>Turns saved events into notices a person can act on. The bell and the notifications page both read from here.</summary>
public static class NoticeFeed
{
    /// <param name="Topic">Bookings, Messages, Money, Hosting or Account: the filter on the page.</param>
    public sealed record Item(Guid Id, string Title, string? Link, DateTime CreatedUtc, bool Read, string Topic, string Icon,
        string? About = null, string? AboutArabic = null);
    private sealed record Content(string Title, string? Link);

    // A provider gets one notice for a new booking and one for the payment: the database's copy is hidden when ours says more.
    public static IQueryable<Notification> For(RoamlyDbContext db, Guid account, bool applicant = false) =>
        db.Notifications.AsNoTracking().Where(row =>
            row.AccountId == account && row.Channel == "InApp" &&
            !(row.EventKey.StartsWith("booking:") && (row.EventKey.EndsWith(":PendingPayment") || row.EventKey.EndsWith(":Confirmed")) &&
                db.Notifications.Any(own => own.AccountId == account && own.Channel == "InApp" && own.EventKey ==
                    "service-agreement:" + row.EventKey.Substring(8, 36).Replace("-", "") +
                    (row.EventKey.EndsWith(":Confirmed") ? ":confirmed" : ":requested"))) &&
            (!applicant || row.EventKey.StartsWith("message:") || row.EventKey.StartsWith("review:")));

    /// <summary>The notices together with the name of the booking, activity or dish each one is about.</summary>
    public static async Task<List<Item>> ShowAll(RoamlyDbContext db, IReadOnlyList<Notification> rows, string role, CancellationToken ct)
    {
        var records = rows.ToDictionary(row => row.Id, row => Record(row.EventKey));
        Guid[] Of(params string[] kinds) => records.Values.Where(row => row.Id != default && kinds.Contains(row.Kind)).Select(row => row.Id).Distinct().ToArray();
        Guid[] payoutIds = Of("payout"), refundIds = Of("refund"), activityIds = Of("activity"), hostingIds = Of("hosting"), inquiryIds = Of("inquiry");
        var bookingOf = Of("booking", "service-agreement").ToDictionary(id => id);
        if (payoutIds.Length > 0)
            foreach (var row in await db.BookingPayouts.Where(row => payoutIds.Contains(row.Id)).Select(row => new { row.Id, row.BookingId }).ToListAsync(ct)) bookingOf[row.Id] = row.BookingId;
        if (refundIds.Length > 0)
            foreach (var row in await db.BookingRefunds.Where(row => refundIds.Contains(row.Id)).Select(row => new { row.Id, row.BookingId }).ToListAsync(ct)) bookingOf[row.Id] = row.BookingId;
        var names = new Dictionary<Guid, (string Title, string? Arabic)>();
        if (bookingOf.Count > 0)
        {
            var bookings = bookingOf.Values.Distinct().ToArray();
            var titles = await db.Bookings.Where(row => bookings.Contains(row.BookingId)).ToDictionaryAsync(row => row.BookingId, row => row.OfferTitle, ct);
            var arabic = await BookingContent.ArabicTitlesAsync(db, bookings, ct);
            foreach (var (id, booking) in bookingOf)
                if (titles.TryGetValue(booking, out var title)) names[id] = (title, arabic.GetValueOrDefault(booking));
        }
        if (activityIds.Length > 0)
            foreach (var row in await db.CoordinationRequests.Where(row => activityIds.Contains(row.RequestId)).Select(row => new { row.RequestId, row.Activity, row.ActivityArabic }).ToListAsync(ct)) names[row.RequestId] = (row.Activity, row.ActivityArabic);
        if (inquiryIds.Length > 0)
            foreach (var row in await db.SupplierInquiries.Where(row => inquiryIds.Contains(row.Id)).Select(row => new { row.Id, row.Activity, row.ActivityArabic }).ToListAsync(ct)) names[row.Id] = (row.Activity, row.ActivityArabic);
        if (hostingIds.Length > 0)
            foreach (var row in await db.HostingRequests.Where(row => hostingIds.Contains(row.Id)).Select(row => new { row.Id, row.Dish }).ToListAsync(ct))
                names[row.Id] = HostDetails.Find(row.Dish) is { } dish ? (dish.English, dish.Arabic) : (row.Dish, null);
        return rows.Select(row => names.TryGetValue(records[row.Id].Id, out var about)
            ? Show(row, role) with { About = about.Title, AboutArabic = about.Arabic } : Show(row, role)).ToList();
    }

    private static (string Kind, Guid Id) Record(string eventKey) =>
        eventKey.Split(':') is [var kind, var id, ..] && Guid.TryParse(id, out var record) ? (kind, record) : ("", default);

    public static Item Show(Notification row, string role)
    {
        var content = JsonSerializer.Deserialize<Content>(row.PayloadJson, JsonSerializerOptions.Web);
        var (topic, icon) = row.EventKey.Split(':')[0] switch
        {
            "booking" or "service-agreement" or "activity" or "offer" or "inquiry" => ("Bookings", "ticket"),
            "message" => ("Messages", "message"),
            "payout" or "invoice" or "subscription" => ("Money", "money"),
            "refund" => ("Money", "refund"),
            "hosting" => ("Hosting", "home"),
            _ => ("Account", "people")
        };
        return new(row.Id, Title(row.EventKey, role) ?? content?.Title ?? "Roamly notification", Link(row.EventKey, role) ?? content?.Link,
            row.CreatedUtc, row.ReadUtc != null, topic, icon);
    }

    // The database writes one general title for every change. The person reads what happened instead.
    private static string? Title(string eventKey, string role) => (eventKey.Split(':')[0], eventKey.Split(':')[^1], role) switch
    {
        ("hosting", "Pending", "Host") => "You have a new hosting request.",
        ("hosting", "Accepted", "Supplier") => "The host accepted your request.",
        ("hosting", "Rejected", "Supplier") => "The host declined your request.",
        ("booking", "PendingPayment", "Traveler") => "Your booking is saved. Sign the agreement next.",
        ("booking", "PendingPayment", _) => "You have a new booking request.",
        ("booking", "Confirmed", _) => "A booking is confirmed.",
        ("booking", "Cancelled", _) => "A booking was cancelled.",
        ("activity", "Pending", "Supplier") => "A travel agency asks for your activity price.",
        ("activity", "Quoted", "Agency") => "The supplier sent a price for your activity.",
        ("activity", "Confirmed", "Supplier") => "The agency agreed to your price. Sign the agreement next.",
        ("activity", "Confirmed", "Agency") => "The activity is added to your package. Sign the agreement next.",
        ("activity", "Signed", "Agency") => "The supplier signed. The activity agreement is complete.",
        ("activity", "Cancelled", "Supplier") => "The agency removed this activity from its package.",
        ("hosting", "Signed", "Supplier") => "The host signed. The agreement is complete.",
        ("activity", "Declined", "Agency") => "The supplier declined your activity request.",
        ("payout", "Settled", _) => "Your share of a booking was transferred.",
        ("payout", "Reversed", _) => "Your share was taken back because the booking was refunded.",
        ("refund", "Requested", "Admin") => "A refund request is waiting for your decision.",
        _ => null
    };

    // Each notice opens the record it is about, on that record's own page.
    private static string? Link(string eventKey, string role) => (eventKey.Split(':'), role) switch
    {
        (["booking", var id, _], not "Admin") => $"/agreements/booking/{id.ToLowerInvariant()}",
        (["service-agreement", var id, "confirmed"], _) when Guid.TryParse(id, out var booking) => $"/agreements/booking/{booking}",
        (["activity", var id, not "SignedTogether"], "Supplier" or "Agency") => $"/agency/activity/{id.ToLowerInvariant()}",
        (["payout", var id, _], _) => $"/billing/transfer/{id.ToLowerInvariant()}",
        _ => null
    };
}
