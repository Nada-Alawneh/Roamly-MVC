using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Roamly.Web.Data;
using Roamly.Web.Data.Entities;

namespace Roamly.Web.Services.Catalog;

/// <summary>Agency requests that wait for a price or for a package, as both sides read them.</summary>
public static class SupplierInquiries
{
    public const string Groups = "Price received|Waiting|In a package|Ended";

    public sealed record Row(SupplierInquiry Request, string Agency, string Supplier, string Place, string PlaceArabic, bool Removed)
    {
        /// <summary>Taken out of its package again, the agreed price can be used for another one while it lasts.</summary>
        public string Status => Request.Status == "Added" && Removed ? "Quoted" : Request.Status;
        public bool Lapsed => Status == "Quoted" && Request.QuoteExpiresUtc <= DateTime.UtcNow;
        public (string Text, string Group) Show(bool agency) => Status switch
        {
            "Pending" => (agency ? "Waiting for supplier price" : "Your price is needed", "Waiting"),
            "Quoted" when Lapsed => ("Price expired", "Ended"),
            "Quoted" => (agency ? "Price waiting for you" : "Waiting for the agency", "Price received"),
            "Added" => ("Added to a package", "In a package"),
            _ => (Status, "Ended")
        };
    }

    public static async Task<List<Row>> ListAsync(RoamlyDbContext db, IQueryable<SupplierInquiry> requests, CancellationToken ct) =>
        (await requests.AsNoTracking().OrderByDescending(row => row.CreatedUtc).Select(row => new
        {
            Request = row,
            Agency = db.PartnerProfiles.Where(profile => profile.AccountId == row.AgencyId).Select(profile => profile.BusinessName).First(),
            Supplier = db.PartnerProfiles.Where(profile => profile.AccountId == row.SupplierId).Select(profile => profile.BusinessName).First(),
            Place = db.Places.Where(place => place.PlaceId == row.PlaceId).Select(place => new { place.EnglishName, place.ArabicName }).First(),
            Removed = db.CoordinationRequests.Any(activity => activity.RequestId == row.RequestId && activity.Status == "Cancelled")
        }).ToListAsync(ct))
        .Select(row => new Row(row.Request, row.Agency, row.Supplier, row.Place.EnglishName, row.Place.ArabicName, row.Removed)).ToList();

    public static void Notify(RoamlyDbContext db, Guid recipient, Guid inquiry, string stage, string title) =>
        db.Notifications.Add(new Notification
        {
            Id = Guid.NewGuid(), AccountId = recipient, EventKey = $"inquiry:{inquiry}:{stage}:{DateTime.UtcNow.Ticks}",
            Channel = "InApp", Status = "Pending", CreatedUtc = DateTime.UtcNow,
            PayloadJson = JsonSerializer.Serialize(new { title, link = $"/agency/requests/{inquiry}" })
        });
}
