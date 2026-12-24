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
[Route("adminDashboard/cases")]
public sealed class CasesController(RoamlyDbContext db, UserManager<RoamlyIdentityUser> users) : Controller
{
    public sealed record Case(Guid Id, string Title, string Status, string? Reference, string? Link, string? TitleArabic = null);
    public sealed record Overview(string Kind, string? Status, List<Case> Rows);

    [HttpGet("")]
    public async Task<IActionResult> Index(string? kind, string? status, CancellationToken ct)
    {
        var admin = await users.GetUserAsync(User);
        if (admin is null || !await db.Accounts.AnyAsync(row => row.AccountId == admin.AccountId && row.RoleCode == "Admin" && !row.IsSuspended, ct))
            return Forbid();
        kind = kind is "Applications" or "Services" or "Packages" or "Hosting" or "Activities" or "Bookings" or "Payouts" ? kind : "Bookings";
        status = status?.Trim();
        if (status?.Length > 30) return BadRequest();

        var now = DateTime.UtcNow;
        IQueryable<Case> query = kind switch
        {
            "Applications" => from review in db.AccountReviews
                join account in db.Accounts on review.AccountId equals account.AccountId
                where string.IsNullOrEmpty(status) || review.Status == status
                orderby review.CreatedUtc descending
                select new Case(review.Id, account.DisplayName, review.Status, review.Reason, "/adminDashboard/account-reviews", null),
            "Services" => db.SupplierServices.Where(row => string.IsNullOrEmpty(status) || row.Status == status).OrderByDescending(row => row.ServiceId).Select(row => new Case(row.ServiceId, row.Title, row.Status, row.Supplier.BusinessName, null, row.TitleArabic)),
            "Packages" => db.AgencyPackages.Where(row => string.IsNullOrEmpty(status) || row.Status == status).OrderByDescending(row => row.PackageId).Select(row => new Case(row.PackageId, row.Title, row.Status, row.Agency.BusinessName, null, row.TitleArabic)),
            "Hosting" => db.HostingRequests.Where(row => string.IsNullOrEmpty(status) || row.Status == status).OrderByDescending(row => row.StartsUtc).Select(row => new Case(row.Id, row.Dish, row.Status, row.DecisionReason, null, null)),
            "Activities" => db.CoordinationRequests.Where(row => string.IsNullOrEmpty(status) || row.Status == status).OrderByDescending(row => row.ActivityLocalTime).Select(row => new Case(row.RequestId, row.Activity, row.Status, row.Reason, null, null)),
            "Payouts" => from payout in db.BookingPayouts
                join booking in db.Bookings on payout.BookingId equals booking.BookingId
                where string.IsNullOrEmpty(status) || payout.Status == status
                orderby payout.CreatedUtc descending
                select new Case(payout.Id, booking.OfferTitle, payout.Status, payout.ProviderReference, "/adminDashboard/cases?kind=Bookings",
                    booking.AgencyPackage != null && booking.AgencyPackage.Title == booking.OfferTitle ? booking.AgencyPackage.TitleArabic
                        : booking.SupplierService != null && booking.SupplierService.Title == booking.OfferTitle ? booking.SupplierService.TitleArabic : null),
            // A booking whose time to sign and pay has passed is shown as expired, like everywhere else.
            _ => db.Bookings.Where(row => string.IsNullOrEmpty(status) ||
                    (row.Status == "PendingPayment" && row.PaymentExpiresUtc <= now ? "Expired" : row.Status) == status)
                .OrderByDescending(row => row.CreatedUtc).Select(row => new Case(row.BookingId, row.OfferTitle,
                    row.Status == "PendingPayment" && row.PaymentExpiresUtc <= now ? "Expired" : row.Status, row.PayoutReference, "/refunds/" + row.BookingId,
                row.AgencyPackage != null && row.AgencyPackage.Title == row.OfferTitle ? row.AgencyPackage.TitleArabic
                    : row.SupplierService != null && row.SupplierService.Title == row.OfferTitle ? row.SupplierService.TitleArabic : null))
        };
        return View(new Overview(kind, status, await query.Take(100).ToListAsync(ct)));
    }
}
