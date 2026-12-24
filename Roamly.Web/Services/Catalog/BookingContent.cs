using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Roamly.Web.Data;

namespace Roamly.Web.Services.Catalog;

/// <summary>Reads the published Arabic wording that belongs to a recorded booking.</summary>
public static class BookingContent
{
    public sealed record Snapshot(string? Details, string? DetailsArabic, DateOnly? Date);

    public static Snapshot Read(string json)
    {
        using var document = JsonDocument.Parse(json);
        var root = document.RootElement;
        if (root.ValueKind != JsonValueKind.Object) return new(null, null, null);
        string? Text(string name) => (root.TryGetProperty(name, out var value) ||
            root.TryGetProperty(JsonNamingPolicy.CamelCase.ConvertName(name), out value)) &&
            value.ValueKind == JsonValueKind.String ? value.GetString() : null;
        return new(Text("Details"), Text("DetailsArabic"),
            DateOnly.TryParseExact(Text("Date"), "yyyy-MM-dd", out var date) ? date : null);
    }

    // A listing renamed after the reservation must not relabel what the traveler booked.
    public static async Task<Dictionary<Guid, string>> ArabicTitlesAsync(RoamlyDbContext db, IEnumerable<Guid> bookings, CancellationToken ct)
    {
        var ids = bookings.Distinct().ToArray();
        if (ids.Length == 0) return [];
        var rows = await db.Bookings.AsNoTracking().Where(row => ids.Contains(row.BookingId))
            .Select(row => new
            {
                row.BookingId,
                Arabic = row.AgencyPackage != null && row.AgencyPackage.Title == row.OfferTitle ? row.AgencyPackage.TitleArabic
                    : row.SupplierService != null && row.SupplierService.Title == row.OfferTitle ? row.SupplierService.TitleArabic : null
            }).ToListAsync(ct);
        return rows.Where(row => !string.IsNullOrWhiteSpace(row.Arabic)).ToDictionary(row => row.BookingId, row => row.Arabic!);
    }

    public static async Task ShowArabicTitles(this Controller controller, RoamlyDbContext db, IEnumerable<Guid> bookings, CancellationToken ct) =>
        controller.ViewData[OfferTitleTagHelper.ViewDataKey] = await ArabicTitlesAsync(db, bookings, ct);
}
