using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Roamly.Web.Data;
using Roamly.Web.Data.Entities;
using Roamly.Web.Services.Catalog;

namespace Roamly.Web.Controllers;

[Authorize(Roles = "Traveler,Supplier,Agency,Host,Admin")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
[Route("billing")]
public sealed class BillingController(RoamlyDbContext db, UserManager<RoamlyIdentityUser> users) : Controller
{
    public sealed record Entry(Guid Id, string Type, string Title, string Status, DateTime Date, long Amount, string Currency,
        byte Digits, string? Reference, Guid? BookingId, bool Simulation, string? AccountName);
    public sealed record InvoicePage(Entry Record, string Party);
    public sealed record Page(bool Admin, string Filter, List<Entry> Entries, Guid? ApplicationId);

    [HttpGet("")]
    public async Task<IActionResult> Index(string? type, CancellationToken ct)
    {
        var identity = await users.GetUserAsync(User);
        if (identity is null) return Forbid();
        var account = await db.Accounts.AsNoTracking().SingleOrDefaultAsync(row => row.AccountId == identity.AccountId && !row.IsSuspended, ct);
        if (account is null || !User.IsInRole(account.RoleCode)) return Forbid();
        var admin = account.RoleCode == "Admin";
        type = type is "payment" or "subscription" or "transfer" or "refund" || (type == "commission" && admin) ? type : "all";
        var entries = await Entries(account, type, ct);
        var applicationId = await db.AccountReviews.Where(row => row.AccountId == account.AccountId && row.Status == "Approved" && row.ReviewerId != null)
            .OrderByDescending(row => row.CreatedUtc).Select(row => (Guid?)row.Id).FirstOrDefaultAsync(ct);
        await this.ShowArabicTitles(db, entries.Where(row => row.BookingId != null).Select(row => row.BookingId!.Value), ct);
        return View(new Page(admin, type, entries.OrderByDescending(row => row.Date).Take(100).ToList(), applicationId));
    }

    // Only records the signed-in account may list can be opened as an invoice.
    [HttpGet("{type:regex(^(payment|subscription|transfer|refund|commission)$)}/{id:guid}")]
    public async Task<IActionResult> Invoice(string type, Guid id, CancellationToken ct)
    {
        var identity = await users.GetUserAsync(User);
        if (identity is null) return Forbid();
        var account = await db.Accounts.AsNoTracking().SingleOrDefaultAsync(row => row.AccountId == identity.AccountId && !row.IsSuspended, ct);
        if (account is null || !User.IsInRole(account.RoleCode)) return Forbid();
        if (type == "commission" && account.RoleCode != "Admin") return NotFound();
        var entry = (await Entries(account, type, ct)).FirstOrDefault(row => row.Id == id);
        if (entry is null) return NotFound();
        if (entry.BookingId is Guid booking) await this.ShowArabicTitles(db, [booking], ct);
        return View(new InvoicePage(entry, entry.AccountName ?? account.DisplayName));
    }

    private async Task<List<Entry>> Entries(Account account, string type, CancellationToken ct)
    {
        var admin = account.RoleCode == "Admin";
        List<Entry> entries = [];
        if (type is "all" or "payment")
            entries.AddRange(await db.PaymentShares.AsNoTracking()
                .Where(row => row.PaidUtc != null && (admin || row.PayerId == account.AccountId))
                .OrderByDescending(row => row.PaidUtc).Take(100)
                .Select(row => new Entry(row.ShareId, "payment", row.Booking.OfferTitle,
                    db.BookingRefunds.Any(refund => refund.BookingId == row.BookingId && refund.Status == "Refunded") ? "Refunded" : "Paid", row.PaidUtc!.Value,
                    row.AmountMinor, row.Booking.CurrencyCode, row.Booking.CurrencyCodeNavigation.MinorUnitDigits, row.ProviderReference,
                    row.BookingId, row.ProviderCode == "JoPACC-Simulation", admin ? row.Payer.DisplayName : null)).ToListAsync(ct));
        if (type is "all" or "subscription")
            entries.AddRange(await db.PlanPurchases.AsNoTracking()
                .Where(row => row.Status == "Paid" && row.PaidUtc != null && (admin || row.AccountId == account.AccountId))
                .OrderByDescending(row => row.PaidUtc).Take(100)
                .Select(row => new Entry(row.PurchaseId, "subscription", row.PlanCode == "traveler-trip" ? "Single Trip" : row.PlanCode == "traveler-monthly" ? "Monthly Unlimited" :
                        row.PlanCode == "traveler-annual" ? "Annual Unlimited" : row.PlanCodeNavigation.DisplayName, "Paid", row.PaidUtc!.Value,
                    row.AmountMinor, row.CurrencyCode, row.CurrencyCodeNavigation.MinorUnitDigits, row.PaymentReference, null,
                    row.PaymentReference != null && row.PaymentReference.StartsWith("demo-subscription-"), admin ? row.Account.DisplayName : null))
                .ToListAsync(ct));
        if (type is "all" or "transfer")
            entries.AddRange(await (from transfer in db.BookingPayouts.AsNoTracking()
                join booking in db.Bookings on transfer.BookingId equals booking.BookingId
                join beneficiary in db.Accounts on transfer.BeneficiaryId equals beneficiary.AccountId
                join currency in db.Currencies on transfer.CurrencyCode equals currency.Code
                where admin || transfer.BeneficiaryId == account.AccountId
                orderby transfer.CreatedUtc descending
                select new Entry(transfer.Id, "transfer", booking.OfferTitle, transfer.Status, transfer.SettledUtc ?? transfer.CreatedUtc,
                    transfer.AmountMinor, transfer.CurrencyCode, currency.MinorUnitDigits, transfer.ProviderReference, booking.BookingId,
                    db.PaymentShares.Any(row => row.BookingId == booking.BookingId && row.ProviderCode == "JoPACC-Simulation"), admin ? beneficiary.DisplayName : null))
                .Take(100).ToListAsync(ct));
        if (type is "all" or "refund")
            entries.AddRange(await db.BookingRefunds.AsNoTracking().Where(row => row.Status == "Refunded" && row.ReviewedUtc != null &&
                    (admin || row.Booking.TravelerId == account.AccountId))
                .OrderByDescending(row => row.ReviewedUtc).Take(100)
                .Select(row => new Entry(row.Id, "refund", row.Booking.OfferTitle, "Refunded", row.ReviewedUtc!.Value,
                    row.AmountMinor, row.Booking.CurrencyCode, row.Booking.CurrencyCodeNavigation.MinorUnitDigits, row.Reference,
                    row.BookingId, true, admin ? row.Booking.Traveler.DisplayName : null)).ToListAsync(ct));
        if (admin && type is ("all" or "commission"))
            entries.AddRange(await db.Bookings.AsNoTracking()
                .Where(row => row.CommissionMinor > 0 && row.ConfirmedUtc != null && row.PaymentShares.Any(share => share.PaidUtc != null))
                .OrderByDescending(row => row.ConfirmedUtc).Take(100)
                .Select(row => new Entry(row.BookingId, "commission", row.OfferTitle,
                    db.BookingRefunds.Any(refund => refund.BookingId == row.BookingId && refund.Status == "Refunded") ? "Reversed" : "Recorded", row.ConfirmedUtc!.Value,
                    row.CommissionMinor!.Value, row.CurrencyCode, row.CurrencyCodeNavigation.MinorUnitDigits, null, row.BookingId,
                    row.PaymentShares.Any(share => share.ProviderCode == "JoPACC-Simulation"), null)).ToListAsync(ct));
        return entries;
    }
}
