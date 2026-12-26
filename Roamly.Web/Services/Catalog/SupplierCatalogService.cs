using Microsoft.EntityFrameworkCore;
using Roamly.Web.Data;
using Roamly.Web.Services.Agreements;
using Roamly.Web.Data.Entities;

namespace Roamly.Web.Services.Catalog;

public sealed class SupplierCatalogService(RoamlyDbContext db)
{
    public sealed record CatalogItem(Guid Id, string Title, string Description, string Supplier, string Place,
        string Branch, int PlaceId, short BranchId, long PriceMinor, string Currency, byte Digits, short? Capacity, string PricingUnit, string Status, string? Availability,
        string? MediaUrl, string? MediaKind, Guid? RequestId, DateTime? StartsUtc, string ArabicPlace, string ArabicBranch,
        string? TitleArabic, string? DescriptionArabic, string? AvailabilityArabic, string? Governorate)
    {
        public DateTime? CreatedUtc { get; init; }
    }

    public IQueryable<PartnerProfile> Profiles(Guid supplierId) =>
        db.PartnerProfiles.Where(profile => profile.AccountId == supplierId && profile.ReviewStatus == "Approved");

    public IQueryable<SupplierService> Services(Guid supplierId) =>
        db.SupplierServices.Where(service => service.SupplierId == supplierId);

    private IQueryable<SupplierService> EligibleForPublic(DateTime now)
    {
        var active = PartnerAccess.Active(db, now);
        return db.SupplierServices.Where(service => active.Any(profile => profile.AccountId == service.SupplierId));
    }

    private IQueryable<CatalogItem> Project(IQueryable<SupplierService> services) =>
        from service in services
        join request in db.HostingRequests on service.ServiceId equals request.ServiceId into requests
        from request in requests.DefaultIfEmpty()
        orderby service.UpdatedUtc descending
        select new CatalogItem(service.ServiceId, service.Title, service.Description, service.Supplier.BusinessName,
            service.Place.EnglishName, service.Branch.EnglishName, service.PlaceId, service.BranchId, service.PriceMinor, service.CurrencyCode,
            service.CurrencyCodeNavigation.MinorUnitDigits, service.Capacity,
            service.PricingUnit, service.Status, service.AvailabilityNotes,
            db.OfferMedia.Where(media => media.ServiceId == service.ServiceId && media.SortOrder == 0)
                .Select(media => media.StorageKey).FirstOrDefault(),
            db.OfferMedia.Where(media => media.ServiceId == service.ServiceId && media.SortOrder == 0)
                .Select(media => media.MediaKind).FirstOrDefault(),
            request == null ? null : request.Id, request == null ? null : request.StartsUtc, service.Place.ArabicName, service.Branch.ArabicName,
            service.TitleArabic, service.DescriptionArabic, service.AvailabilityArabic, service.Place.Governorate) { CreatedUtc = service.CreatedUtc };

    public Task<List<CatalogItem>> ListAsync(Guid supplierId, CancellationToken ct) =>
        Project(Services(supplierId).AsNoTracking()).ToListAsync(ct);

    public Task<List<CatalogItem>> PublicAsync(CancellationToken ct, Guid[]? ids = null)
    {
        var now = DateTime.UtcNow;
        // Signing and payment come first, so a dish of one day closes the evening before it.
        var tomorrow = TimeZoneInfo.ConvertTimeToUtc(TimeZoneInfo.ConvertTimeFromUtc(now, Roamly.Web.Services.Hosting.HostingService.JordanTime).Date.AddDays(1), Roamly.Web.Services.Hosting.HostingService.JordanTime);
        var services = EligibleForPublic(now).Where(service => service.Status == "Published" &&
            !db.HostingRequests.Any(row => row.ServiceId == service.ServiceId && (row.Status != "Accepted" || row.StartsUtc < tomorrow)))
            .AsNoTracking();
        if (ids is not null) services = services.Where(service => ids.Contains(service.ServiceId));
        return Project(services).ToListAsync(ct);
    }

    public async Task<bool> SetPublicationAsync(Guid supplierId, Guid serviceId, bool publish, CancellationToken ct)
    {
        var query = Services(supplierId).Where(service => service.ServiceId == serviceId && service.Status != "Archived");
        if (publish)
        {
            var now = DateTime.UtcNow;
            query = query.Where(service => EligibleForPublic(now).Any(row => row.ServiceId == service.ServiceId) &&
                !db.HostingRequests.Any(row => row.ServiceId == service.ServiceId &&
                    (row.Status != "Accepted" || row.StartsUtc <= now)));
            // The host's fee is protected first: her cooking is sold only after she and the supplier sign.
            if (await PartnerSignatures.Missing(db, "service", serviceId, ct) || await PartnerSignatures.InsidePackage(db, serviceId, null, ct)) return false;
        }
        return await query.ExecuteUpdateAsync(set => set.SetProperty(service => service.Status, publish ? "Published" : "Unpublished")
            .SetProperty(service => service.UpdatedUtc, DateTime.UtcNow), ct) == 1;
    }

    public async Task<Guid?> DraftFromHostingAsync(Guid supplierId, Guid requestId, int placeId,
        string description, long priceMinor, string? media, CancellationToken ct, string? titleArabic = null,
        string? descriptionArabic = null, string? title = null)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        var request = await db.HostingRequests.AsNoTracking().SingleOrDefaultAsync(row => row.Id == requestId &&
            row.SupplierId == supplierId && row.Status == "Accepted" && row.ServiceId == null && row.StartsUtc > DateTime.UtcNow, ct);
        if (request is null || !await PartnerSignatures.HostingSigned(db, requestId, ct) || !await Profiles(supplierId).AnyAsync(ct) ||
            !await db.Places.AnyAsync(row => row.PlaceId == placeId && row.IsActive, ct)) return null;

        var cookingBranch = await db.ServiceBranches.Where(branch => branch.Code == "cooking")
            .Select(branch => branch.BranchId).SingleAsync(ct);
        var service = new SupplierService
        {
            ServiceId = Guid.NewGuid(), SupplierId = supplierId, Title = string.IsNullOrWhiteSpace(title) ? request.Dish : title, Description = description,
            TitleArabic = titleArabic, DescriptionArabic = descriptionArabic,
            BranchId = cookingBranch, PlaceId = placeId, PricingUnit = "Person", Capacity = request.PartySize,
            CurrencyCode = "JOD", PriceMinor = priceMinor, Status = "Draft",
            HeritageDish = request.Dish[..Math.Min(request.Dish.Length, 120)]
        };
        db.SupplierServices.Add(service);
        if (media is not null)
            db.OfferMedia.Add(new OfferMedium { ServiceId = service.ServiceId, MediaKind = Roamly.Web.Services.Media.PhotoStore.IsVideo(media) ? "Video" : "Image", StorageKey = media });
        await db.SaveChangesAsync(ct);
        var changed = await db.HostingRequests.Where(row => row.Id == requestId && row.SupplierId == supplierId &&
                row.Status == "Accepted" && row.ServiceId == null)
            .ExecuteUpdateAsync(set => set.SetProperty(row => row.ServiceId, service.ServiceId), ct);
        if (changed != 1) return null;
        await transaction.CommitAsync(ct);
        return service.ServiceId;
    }
}
