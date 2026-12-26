using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Roamly.Web.Data;
using Roamly.Web.Data.Entities;

namespace Roamly.Web.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = "Admin")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
[Route("admin/cases")]
public sealed class CasesController(RoamlyDbContext db, UserManager<RoamlyIdentityUser> users) : Controller
{
    public sealed record Case(Guid Id, string Title, string Status, string? Reference, string? Link, string? TitleArabic = null)
    {
        // What the table is filtered by: when, what sort of record and where.
        public DateTime? When { get; init; }
        public string? Type { get; init; }
        public string? TypeArabic { get; init; }
        public int? PlaceId { get; init; }
    }
    public sealed record Overview(string Kind, string? Status, List<Case> Rows, Dictionary<int, Place> Places);

    [HttpGet("")]
    public async Task<IActionResult> Index(string? kind, string? status, CancellationToken ct)
    {
        var admin = await users.GetUserAsync(User);
        if (admin is null || !await db.Accounts.AnyAsync(row => row.AccountId == admin.AccountId && row.RoleCode == "Admin" && !row.IsSuspended, ct))
            return Forbid();
        kind = kind is "Applications" or "Services" or "Packages" or "Hosting" or "Activities" or "Bookings" or "Payouts" ? kind : "Bookings";
        status = status?.Trim();
        if (status?.Length > 30) return BadRequest();

        // The table filters on the page; a status in the address only picks the filter it opens with.
        var now = DateTime.UtcNow;
        IQueryable<Case> query = kind switch
        {
            "Applications" => from review in db.AccountReviews
                join account in db.Accounts on review.AccountId equals account.AccountId
                orderby review.CreatedUtc descending
                select new Case(review.Id, account.DisplayName, review.Status, review.Reason, "/admin/account-reviews/" + review.AccountId, null)
                    { When = review.CreatedUtc, Type = account.RoleCode == "Agency" ? "Travel agency" : account.RoleCode == "Host" ? "Local host" : account.RoleCode },
            "Services" => db.SupplierServices.OrderByDescending(row => row.CreatedUtc).Select(row => new Case(row.ServiceId, row.Title, row.Status, row.Supplier.BusinessName, row.Status == "Published" ? "/jordan/reserve/service/" + row.ServiceId : null, row.TitleArabic)
                { When = row.CreatedUtc, PlaceId = row.PlaceId, Type = row.Branch.Category.EnglishName, TypeArabic = row.Branch.Category.ArabicName }),
            "Packages" => db.AgencyPackages.OrderByDescending(row => row.CreatedUtc).Select(row => new Case(row.PackageId, row.Title, row.Status, row.Agency.BusinessName, row.Status == "Published" ? "/jordan/reserve/package/" + row.PackageId : null, row.TitleArabic)
                { When = row.StartDate == null ? null : row.StartDate.Value.ToDateTime(TimeOnly.MinValue), PlaceId = row.PlaceId }),
            "Hosting" => db.HostingRequests.OrderByDescending(row => row.CreatedUtc).ThenByDescending(row => row.StartsUtc).Select(row => new Case(row.Id, row.Dish, row.Status, row.DecisionReason, null, null) { When = row.StartsUtc, PlaceId = row.PlaceId }),
            "Activities" => db.CoordinationRequests.OrderByDescending(row => row.CreatedUtc).ThenByDescending(row => row.ActivityLocalTime).Select(row => new Case(row.RequestId, row.Activity, row.Status, row.Supplier.BusinessName, null, row.ActivityArabic) { When = row.ActivityLocalTime, PlaceId = row.PlaceId }),
            "Payouts" => from payout in db.BookingPayouts
                join booking in db.Bookings on payout.BookingId equals booking.BookingId
                orderby payout.CreatedUtc descending
                select new Case(payout.Id, booking.OfferTitle, payout.Status, db.Accounts.Where(row => row.AccountId == payout.BeneficiaryId).Select(row => row.DisplayName).FirstOrDefault(), "/billing/transfer/" + payout.Id,
                    booking.AgencyPackage != null && booking.AgencyPackage.Title == booking.OfferTitle ? booking.AgencyPackage.TitleArabic
                        : booking.SupplierService != null && booking.SupplierService.Title == booking.OfferTitle ? booking.SupplierService.TitleArabic : null)
                    { When = payout.CreatedUtc },
            // A booking whose time to sign and pay has passed is shown as expired, like everywhere else.
            _ => db.Bookings.OrderByDescending(row => row.CreatedUtc).Select(row => new Case(row.BookingId, row.OfferTitle,
                    row.Status == "PendingPayment" && row.PaymentExpiresUtc <= now ? "Expired" : row.Status, db.Accounts.Where(person => person.AccountId == row.TravelerId).Select(person => person.DisplayName).FirstOrDefault(), "/refunds/" + row.BookingId,
                row.AgencyPackage != null && row.AgencyPackage.Title == row.OfferTitle ? row.AgencyPackage.TitleArabic
                    : row.SupplierService != null && row.SupplierService.Title == row.OfferTitle ? row.SupplierService.TitleArabic : null)
                { When = row.ServiceDate.ToDateTime(TimeOnly.MinValue), Type = row.PackageId != null ? "Package" : "Service" })
        };
        var rows = await query.Take(300).ToListAsync(ct);
        // Requests an agency has not added to a package yet are activity requests too.
        if (kind == "Activities")
            rows.InsertRange(0, await db.SupplierInquiries.Where(row => row.Status != "Added").OrderByDescending(row => row.CreatedUtc).Take(300)
                .Select(row => new Case(row.Id, row.Activity, row.Status,
                    db.PartnerProfiles.Where(profile => profile.AccountId == row.SupplierId).Select(profile => profile.BusinessName).FirstOrDefault(), null, row.ActivityArabic)
                    { When = row.LocalTime, PlaceId = row.PlaceId }).ToListAsync(ct));
        var places = await db.Places.AsNoTracking().Where(row => rows.Select(item => item.PlaceId).Contains(row.PlaceId)).ToDictionaryAsync(row => row.PlaceId, ct);
        return View(new Overview(kind, status, rows, places));
    }
}
