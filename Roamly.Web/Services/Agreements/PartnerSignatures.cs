using Microsoft.EntityFrameworkCore;
using Roamly.Web.Data;

namespace Roamly.Web.Services.Agreements;

/// <summary>
/// The one place that says whether the people behind an offer have signed with each other. A package needs the agency and the supplier on every
/// activity, and a cooking experience needs the supplier and the host. Until then travelers see the offer but cannot book it.
/// </summary>
public static class PartnerSignatures
{
    public static async Task<HashSet<Guid>> UnsignedPackages(RoamlyDbContext db, IReadOnlyCollection<Guid> ids, CancellationToken ct)
    {
        if (ids.Count == 0) return [];
        var activities = await db.CoordinationRequests.AsNoTracking().Where(row => ids.Contains(row.PackageId) && row.Status == "Confirmed")
            .Select(row => new { row.PackageId, row.ServiceId, Signed = db.AgreementSignatures.Count(sign => sign.AgreementKind == "activity" &&
                sign.AgreementId == row.RequestId && (sign.SignerId == row.AgencyId || sign.SignerId == row.SupplierId)) == 2 }).ToListAsync(ct);
        // An activity can include a dish cooked by a host, and her agreement counts too.
        var hosted = await UnsignedServices(db, activities.Where(row => row.ServiceId != null).Select(row => row.ServiceId!.Value).Distinct().ToArray(), ct);
        return activities.Where(row => !row.Signed || (row.ServiceId is Guid service && hosted.Contains(service))).Select(row => row.PackageId).ToHashSet();
    }

    public static async Task<HashSet<Guid>> UnsignedServices(RoamlyDbContext db, IReadOnlyCollection<Guid> ids, CancellationToken ct) =>
        ids.Count == 0 ? [] : (await db.HostingRequests.AsNoTracking().Where(row => row.ServiceId != null && ids.Contains(row.ServiceId.Value) && row.Status == "Accepted" &&
            db.AgreementSignatures.Count(sign => sign.AgreementKind == "hosting" && sign.AgreementId == row.Id &&
                (sign.SignerId == row.SupplierId || sign.SignerId == row.HostId)) < 2).Select(row => row.ServiceId!.Value).ToListAsync(ct)).ToHashSet();

    public static async Task<bool> HostingSigned(RoamlyDbContext db, Guid request, CancellationToken ct) =>
        await db.HostingRequests.AnyAsync(row => row.Id == request && db.AgreementSignatures.Count(sign => sign.AgreementKind == "hosting" &&
            sign.AgreementId == row.Id && (sign.SignerId == row.SupplierId || sign.SignerId == row.HostId)) == 2, ct);

    /// <summary>A host cooks once for one group, so her dish is sold on its own or inside one package, never both.</summary>
    public static Task<bool> InsidePackage(RoamlyDbContext db, Guid service, Guid? except, CancellationToken ct) =>
        db.CoordinationRequests.AnyAsync(row => row.ServiceId == service && row.RequestId != except && (row.Status == "Confirmed" || row.Status == "Quoted") &&
            db.HostingRequests.Any(host => host.ServiceId == service), ct);

    public static async Task<bool> Missing(RoamlyDbContext db, string kind, Guid offer, CancellationToken ct) =>
        (kind == "package" ? await UnsignedPackages(db, [offer], ct) : await UnsignedServices(db, [offer], ct)).Count > 0;
}
