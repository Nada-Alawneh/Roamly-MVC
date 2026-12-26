using System.Data;
using System.Text.Json;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Roamly.Web.Data;
using Roamly.Web.Data.Entities;
using Roamly.Web.Services.Payments;
using Roamly.Web.Services.Catalog;

using Roamly.Web.Services.Email;

namespace Roamly.Web.Controllers;

[Authorize(Roles = "Traveler,Supplier,Agency,Admin")]
[AutoValidateAntiforgeryToken]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
[Route("refunds")]
public sealed class RefundsController(RoamlyDbContext db, UserManager<RoamlyIdentityUser> users, PaymentEnvironment mode) : Controller
{
    public sealed record Page(Booking Booking, BookingRefund? Refund, bool CanRequest, bool CanReview);
    public sealed record Entry(Guid BookingId, string Title, string Status, DateTime RequestedUtc);

    [Authorize(Roles = "Admin")]
    [HttpGet("")]
    public async Task<IActionResult> Index(CancellationToken ct)
    {
        if (await Actor(ct) is not { RoleCode: "Admin" }) return Forbid();
        var requests = await db.BookingRefunds.AsNoTracking().OrderByDescending(row => row.RequestedUtc).Take(100)
            .Select(row => new Entry(row.BookingId, row.Booking.OfferTitle, row.Status, row.RequestedUtc)).ToListAsync(ct);
        await this.ShowArabicTitles(db, requests.Select(row => row.BookingId), ct);
        return View(requests);
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> Detail(Guid id, CancellationToken ct)
    {
        var actor = await Actor(ct);
        if (actor is null) return Forbid();
        var booking = await Visible(actor).AsNoTracking().Include(row => row.CurrencyCodeNavigation)
            .SingleOrDefaultAsync(row => row.BookingId == id, ct);
        if (booking is null) return NotFound();
        var refund = await db.BookingRefunds.AsNoTracking().SingleOrDefaultAsync(row => row.BookingId == id, ct);
        var enabled = mode.IsSimulation(HttpContext);
        await this.ShowArabicTitles(db, [id], ct);
        return View(new Page(booking, refund,
            enabled && (booking.TravelerId == actor.AccountId || booking.PartnerId == actor.AccountId) && refund is null && await StillOpen(booking, ct) && await HasSimulatedCapture(booking, ct),
            enabled && actor.RoleCode == "Admin" && refund?.Status == "Requested"));
    }

    [HttpPost("{id:guid}/request")]
    [Authorize(Roles = "Traveler,Supplier,Agency")]
    public async Task<IActionResult> RequestRefund(Guid id, string? reason, CancellationToken ct)
    {
        if (!mode.IsSimulation(HttpContext)) return NotFound();
        var actor = await Actor(ct);
        if (actor is null) return Forbid();
        if (reason?.Trim() is not { Length: >= 3 and <= 500 } text)
            return Notice(id, "Enter a reason for the refund.");
        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        await LockPayments(ct);
        var booking = await Visible(actor).SingleOrDefaultAsync(row => row.BookingId == id && (row.TravelerId == actor.AccountId || row.PartnerId == actor.AccountId), ct);
        if (booking is null) return NotFound();
        if (!await StillOpen(booking, ct)) return Notice(id, "Refund requests close one week after the trip ends.");
        if (!await HasSimulatedCapture(booking, ct))
            return Notice(id, "Only a confirmed, paid booking can be refunded here.");
        if (await db.BookingRefunds.AnyAsync(row => row.BookingId == id, ct))
            return RedirectToAction(nameof(Detail), new { id });

        var refund = new BookingRefund { Id = Guid.NewGuid(), BookingId = id, RequestedById = actor.AccountId,
            RequestedUtc = DateTime.UtcNow, Reason = text, Status = "Requested", AmountMinor = booking.GrossMinor };
        db.BookingRefunds.Add(refund);
        var recipients = await db.Accounts.Where(row => row.RoleCode == "Admin" && !row.IsSuspended)
            .Select(row => row.AccountId).ToListAsync(ct);
        recipients.Add(booking.PartnerId == actor.AccountId ? booking.TravelerId : booking.PartnerId);
        Notify(refund, recipients, "Refund requested");
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
        return Notice(id, "Refund request submitted.", true);
    }

    [Authorize(Roles = "Admin")]
    [HttpPost("{id:guid}/review")]
    public async Task<IActionResult> Review(Guid id, string? decision, string? note, CancellationToken ct)
    {
        if (!mode.IsSimulation(HttpContext)) return NotFound();
        if (await Actor(ct) is not { RoleCode: "Admin" } admin) return Forbid();
        if (decision is not ("Approve" or "Decline") || note?.Trim() is not { Length: >= 3 and <= 500 } explanation)
            return Notice(id, "Enter a review note and choose a decision.");

        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        await LockPayments(ct);
        var refund = await db.BookingRefunds.Include(row => row.Booking).SingleOrDefaultAsync(row => row.BookingId == id, ct);
        if (refund is null) return NotFound();
        if (refund.Status != "Requested") return RedirectToAction(nameof(Detail), new { id });
        var booking = refund.Booking;
        var now = DateTime.UtcNow;
        if (decision == "Approve")
        {
            if (refund.AmountMinor != booking.GrossMinor || !await HasSimulatedCapture(booking, ct))
                return Notice(id, "Payment details changed. The refund could not be processed.");
            var payouts = await db.BookingPayouts.Where(row => row.BookingId == id).ToListAsync(ct);
            if (payouts.Sum(row => row.AmountMinor) + (booking.CommissionMinor ?? 0) != refund.AmountMinor ||
                payouts.Any(row => row.Status is not ("Settled" or "Pending" or "Failed") ||
                    (row.Status == "Settled" && (row.ProviderReference?.StartsWith("demo-transfer-", StringComparison.Ordinal) != true ||
                                                  row.SettledUtc is null))))
                return Notice(id, "Transfer records need review before refunding.");
            foreach (var payout in payouts)
                payout.Status = payout.Status == "Settled" ? "Reversed" : "Cancelled";
            booking.Status = "Cancelled";
            refund.Status = "Refunded";
            refund.Reference = $"demo-refund-{refund.Id:N}";
            Notify(refund, [booking.TravelerId, booking.PartnerId], "Refund completed");
            await InvoiceMail.QueueAsync(db, booking.TravelerId, "refund", refund.Id, booking.OfferTitle, refund.AmountMinor, booking.CurrencyCode, ct, booking);
        }
        else
        {
            refund.Status = "Declined";
            Notify(refund, [booking.TravelerId, booking.PartnerId], "Refund declined");
        }
        refund.ReviewedById = admin.AccountId;
        refund.ReviewNote = explanation;
        refund.ReviewedUtc = now;
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
        return Notice(id, refund.Status == "Refunded" ? "Refund completed." : "Refund declined.", true);
    }

    private Task<int> LockPayments(CancellationToken ct) => db.Database.ExecuteSqlRawAsync("""
        DECLARE @result int;
        EXEC @result = sp_getapplock @Resource = 'roamly-demo-payment', @LockMode = 'Exclusive', @LockOwner = 'Transaction', @LockTimeout = 5000;
        IF @result < 0 THROW 51071, 'Checkout is busy.', 1;
        """, ct);

    private async Task<bool> StillOpen(Booking booking, CancellationToken ct) =>
        Roamly.Web.Services.Agreements.BookingDesk.RefundOpen((await Roamly.Web.Services.Agreements.BookingDesk.LastDays(db.Bookings.Where(row => row.BookingId == booking.BookingId), ct))[booking.BookingId]);

    private async Task<bool> HasSimulatedCapture(Booking booking, CancellationToken ct)
    {
        if (booking.Status != "Confirmed" || booking.PaymentMode != "Full" || booking.PayoutReference != null) return false;
        var charges = await db.PaymentShares.AsNoTracking().Where(row => row.BookingId == booking.BookingId)
            .Select(row => new { row.PayerId, row.AmountMinor, row.ProviderCode, row.PaidUtc }).ToListAsync(ct);
        return charges.Count == 1 && charges[0].PayerId == booking.TravelerId && charges[0].AmountMinor == booking.GrossMinor &&
            charges[0].ProviderCode == "JoPACC-Simulation" && charges[0].PaidUtc != null;
    }

    private void Notify(BookingRefund refund, IEnumerable<Guid> recipients, string title)
    {
        foreach (var recipient in recipients.Distinct())
            db.Notifications.Add(new Notification { Id = Guid.NewGuid(), AccountId = recipient, Channel = "InApp",
                EventKey = $"refund:{refund.Id:N}:{refund.Status}", Status = "Pending",
                PayloadJson = JsonSerializer.Serialize(new { title, link = $"/refunds/{refund.BookingId}" }) });
    }

    private IQueryable<Booking> Visible(Account actor) => db.Bookings.Where(row =>
        actor.RoleCode == "Admin" || row.TravelerId == actor.AccountId || row.PartnerId == actor.AccountId);

    private async Task<Account?> Actor(CancellationToken ct)
    {
        var identity = await users.GetUserAsync(User);
        if (identity is null || identity.MustChangePassword) return null;
        var actor = await db.Accounts.AsNoTracking().SingleOrDefaultAsync(row => row.AccountId == identity.AccountId && !row.IsSuspended, ct);
        return actor is not null && User.IsInRole(actor.RoleCode) ? actor : null;
    }

    private IActionResult Notice(Guid id, string message, bool success = false)
    {
        TempData[success ? "HostingNotice" : "HostingError"] = message;
        return RedirectToAction(nameof(Detail), new { id });
    }
}
