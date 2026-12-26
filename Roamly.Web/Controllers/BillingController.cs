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
        byte Digits, string? Reference, Guid? BookingId, bool Simulation, string? With);
    public sealed record InvoicePage(Entry Record, Party From, Party To, IReadOnlyList<Line> Lines, IReadOnlyList<Line> Breakdown, string? PaidBy);
    /// <summary>Text people wrote stays as it is; site wording is translated by the page.</summary>
    public sealed record Party(string Name, string? Detail, string? Email);
    public sealed record Line(string Label, string Value, bool Written = false);
    public sealed record Page(bool Admin, string Filter, List<Entry> Entries);

    [HttpGet("")]
    public async Task<IActionResult> Index(string? type, CancellationToken ct)
    {
        var identity = await users.GetUserAsync(User);
        if (identity is null) return Forbid();
        var account = await db.Accounts.AsNoTracking().SingleOrDefaultAsync(row => row.AccountId == identity.AccountId && !row.IsSuspended, ct);
        if (account is null || !User.IsInRole(account.RoleCode)) return Forbid();
        var admin = account.RoleCode == "Admin";
        // The table holds every record and filters on the page; the address only picks the filter it opens with.
        type = type is "payment" or "subscription" or "transfer" or "refund" || (type == "commission" && admin) ? type : "all";
        var entries = await Entries(account, "all", ct);
        // Providers read their plan and registration payments on the subscription page.
        if (account.RoleCode is "Supplier" or "Agency") entries.RemoveAll(row => row.Type == "subscription");
        await this.ShowArabicTitles(db, entries.Where(row => row.BookingId != null).Select(row => row.BookingId!.Value), ct);
        return View(new Page(admin, type, entries.OrderByDescending(row => row.Date).ToList()));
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
        return View(await Details(account, entry, ct));
    }

    // Who issued it, who it is for and what it pays for, read from the records behind the entry.
    private async Task<InvoicePage> Details(Account viewer, Entry entry, CancellationToken ct)
    {
        var roamly = new Party("Roamly", "Jordan travel platform", null);
        async Task<Party> Of(Guid id) => await db.Accounts.AsNoTracking().Where(row => row.AccountId == id)
            .Select(row => new Party(row.PartnerProfileAccount != null ? row.PartnerProfileAccount.BusinessName : row.DisplayName,
                row.RoleCode == "Agency" ? "Travel agency" : row.RoleCode == "Host" ? "Local host" : row.RoleCode, row.Email)).SingleAsync(ct);
        string Money(long minor) => Roamly.Web.Services.Display.Price.Text(minor, entry.Digits, entry.Currency);
        List<Line> lines = [], breakdown = [];

        if (entry.Type == "subscription")
        {
            var plan = await db.PlanPurchases.AsNoTracking().Where(row => row.PurchaseId == entry.Id)
                .Select(row => new { row.AccountId, row.ChargeKind, row.StartsUtc, row.EndsUtc }).SingleAsync(ct);
            lines.Add(new("Charge", plan.ChargeKind == "Registration" ? "One-time registration fee" : "Partner subscription"));
            if (plan.StartsUtc is DateTime from && plan.EndsUtc is DateTime until)
                lines.Add(new("Period", $"{from:yyyy-MM-dd} → {until:yyyy-MM-dd}", true));
            breakdown.Add(new(plan.ChargeKind == "Registration" ? "One-time registration fee" : "Partner subscription", Money(entry.Amount), true));
            return new(entry, roamly, await Of(plan.AccountId), lines, breakdown, entry.Simulation ? "JoPACC" : null);
        }

        var booking = await db.Bookings.AsNoTracking().Where(row => row.BookingId == entry.BookingId)
            .Select(row => new { row.TravelerId, row.PartnerId, row.ServiceDate, row.PartySize, row.GrossMinor, row.CommissionMinor, Package = row.PackageId != null || row.CustomOfferId != null })
            .SingleAsync(ct);
        var partner = await Of(booking.PartnerId);
        lines.Add(new("Type", booking.Package ? "Travel package" : "Local experience"));
        lines.Add(new("Provided by", partner.Name, true));
        lines.Add(new("Visit date", booking.ServiceDate.ToString("yyyy-MM-dd"), true));
        lines.Add(new("Guests", booking.PartySize.ToString(), true));
        var method = entry.Simulation ? "JoPACC" : null;
        var admin = viewer.RoleCode == "Admin";
        switch (entry.Type)
        {
            case "payment":
                breakdown.Add(new("Price per person", Money(booking.GrossMinor / Math.Max((short)1, booking.PartySize)), true));
                breakdown.Add(new("Guests", "× " + booking.PartySize, true));
                var payer = await db.PaymentShares.AsNoTracking().Where(row => row.ShareId == entry.Id).Select(row => row.PayerId).SingleAsync(ct);
                return new(entry, roamly, await Of(payer), lines, breakdown, method);
            case "refund":
                return new(entry, roamly, await Of(booking.TravelerId), lines, breakdown, method);
            case "commission":
                breakdown.Add(new("Booking total", Money(booking.GrossMinor), true));
                return new(entry, partner, roamly, lines, breakdown, method);
            default:
                var beneficiary = await db.BookingPayouts.AsNoTracking().Where(row => row.Id == entry.Id).Select(row => row.BeneficiaryId).SingleAsync(ct);
                // The provider sees how the total was shared. A host or a second supplier sees only the own amount.
                if (beneficiary == booking.PartnerId || admin)
                {
                    breakdown.Add(new("Booking total", Money(booking.GrossMinor), true));
                    if (booking.CommissionMinor is long fee) breakdown.Add(new("Roamly commission (20%)", "− " + Money(fee), true));
                    var others = booking.GrossMinor - (booking.CommissionMinor ?? 0) - entry.Amount;
                    if (others > 0) breakdown.Add(new("Paid to others on this booking", "− " + Money(others), true));
                }
                return new(entry, roamly, await Of(beneficiary), lines, breakdown, method);
        }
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
                    row.BookingId, row.ProviderCode == "JoPACC-Simulation",
                    admin ? row.Payer.DisplayName : db.Accounts.Where(person => person.AccountId == row.Booking.PartnerId).Select(person => person.PartnerProfileAccount != null ? person.PartnerProfileAccount.BusinessName : person.DisplayName).FirstOrDefault())).ToListAsync(ct));
        if (type is "all" or "subscription")
            entries.AddRange(await db.PlanPurchases.AsNoTracking()
                .Where(row => row.Status == "Paid" && row.PaidUtc != null && (admin || row.AccountId == account.AccountId))
                .OrderByDescending(row => row.PaidUtc).Take(100)
                .Select(row => new Entry(row.PurchaseId, "subscription", row.PlanCode == "traveler-trip" ? "Single Trip" : row.PlanCode == "traveler-monthly" ? "Monthly Unlimited" :
                        row.PlanCode == "traveler-annual" ? "Annual Unlimited" : row.PlanCodeNavigation.DisplayName, "Paid", row.PaidUtc!.Value,
                    row.AmountMinor, row.CurrencyCode, row.CurrencyCodeNavigation.MinorUnitDigits, row.PaymentReference, null,
                    row.PaymentReference != null && row.PaymentReference.StartsWith("demo-subscription-"), admin ? row.Account.DisplayName : "Roamly"))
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
                    db.PaymentShares.Any(row => row.BookingId == booking.BookingId && row.ProviderCode == "JoPACC-Simulation"),
                    // The provider sees the traveler whose money it is; a host or a second supplier sees who they worked with.
                    admin ? beneficiary.DisplayName : booking.PartnerId == account.AccountId
                        ? db.Accounts.Where(person => person.AccountId == booking.TravelerId).Select(person => person.PartnerProfileAccount != null ? person.PartnerProfileAccount.BusinessName : person.DisplayName).FirstOrDefault()
                        : db.Accounts.Where(person => person.AccountId == booking.PartnerId).Select(person => person.PartnerProfileAccount != null ? person.PartnerProfileAccount.BusinessName : person.DisplayName).FirstOrDefault()))
                .Take(100).ToListAsync(ct));
        if (type is "all" or "refund")
            entries.AddRange(await db.BookingRefunds.AsNoTracking().Where(row => row.Status == "Refunded" && row.ReviewedUtc != null &&
                    (admin || row.Booking.TravelerId == account.AccountId))
                .OrderByDescending(row => row.ReviewedUtc).Take(100)
                .Select(row => new Entry(row.Id, "refund", row.Booking.OfferTitle, "Refunded", row.ReviewedUtc!.Value,
                    row.AmountMinor, row.Booking.CurrencyCode, row.Booking.CurrencyCodeNavigation.MinorUnitDigits, row.Reference,
                    row.BookingId, true,
                    admin ? row.Booking.Traveler.DisplayName : db.Accounts.Where(person => person.AccountId == row.Booking.PartnerId).Select(person => person.PartnerProfileAccount != null ? person.PartnerProfileAccount.BusinessName : person.DisplayName).FirstOrDefault())).ToListAsync(ct));
        if (admin && type is ("all" or "commission"))
            entries.AddRange(await db.Bookings.AsNoTracking()
                .Where(row => row.CommissionMinor > 0 && row.ConfirmedUtc != null && row.PaymentShares.Any(share => share.PaidUtc != null))
                .OrderByDescending(row => row.ConfirmedUtc).Take(100)
                .Select(row => new Entry(row.BookingId, "commission", row.OfferTitle,
                    db.BookingRefunds.Any(refund => refund.BookingId == row.BookingId && refund.Status == "Refunded") ? "Reversed" : "Recorded", row.ConfirmedUtc!.Value,
                    row.CommissionMinor!.Value, row.CurrencyCode, row.CurrencyCodeNavigation.MinorUnitDigits, null, row.BookingId,
                    row.PaymentShares.Any(share => share.ProviderCode == "JoPACC-Simulation"),
                    db.Accounts.Where(person => person.AccountId == row.PartnerId).Select(person => person.PartnerProfileAccount != null ? person.PartnerProfileAccount.BusinessName : person.DisplayName).FirstOrDefault())).ToListAsync(ct));
        return entries;
    }
}
