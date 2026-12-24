using System.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Roamly.Web.Data;
using Roamly.Web.Data.Entities;
using Roamly.Web.Services.Agreements;

namespace Roamly.Web.Controllers;

// An unpaid reservation can be given up: the traveler cancels it, or the supplier or travel agency declines it.
// A paid booking goes through the refund request instead.
[Authorize(Roles = "Traveler,Supplier,Agency")]
[AutoValidateAntiforgeryToken]
[Route("reservations")]
public sealed class ReservationsController(RoamlyDbContext db, UserManager<RoamlyIdentityUser> users) : Controller
{
    [HttpPost("{id:guid}/cancel")]
    public async Task<IActionResult> Cancel(Guid id, CancellationToken ct)
    {
        if (await users.GetUserAsync(User) is not { MustChangePassword: false } identity) return Forbid();
        var account = await db.Accounts.AsNoTracking().SingleOrDefaultAsync(row => row.AccountId == identity.AccountId && !row.IsSuspended, ct);
        if (account is null || !User.IsInRole(account.RoleCode)) return Forbid();
        var traveler = account.RoleCode == "Traveler";

        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        // The same lock payments take, so a reservation cannot be paid and cancelled at once.
        await db.Database.ExecuteSqlRawAsync("""
            DECLARE @result int;
            EXEC @result = sp_getapplock @Resource = 'roamly-demo-payment', @LockMode = 'Exclusive', @LockOwner = 'Transaction', @LockTimeout = 5000;
            IF @result < 0 THROW 51071, 'Checkout is busy.', 1;
            """, ct);
        var booking = await db.Bookings.SingleOrDefaultAsync(row => row.BookingId == id &&
            (traveler ? row.TravelerId == account.AccountId : row.PartnerId == account.AccountId), ct);
        if (booking is null) return NotFound();
        var back = traveler ? "/jordan/my-trips" : BookingSignatures.PartnerPage(booking);
        if (booking.Status != "PendingPayment" ||
            await db.PaymentShares.AnyAsync(row => row.BookingId == id && row.PaidUtc != null, ct) ||
            await db.JoPaccCheckoutAttempts.AnyAsync(row => row.BookingId == id, ct))
        {
            TempData["HostingError"] = "This reservation can no longer be cancelled here.";
            return LocalRedirect(back);
        }
        booking.Status = "Cancelled";
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
        TempData["HostingNotice"] = traveler ? "Reservation cancelled. Nothing was charged." : "Booking request declined. The traveler was notified.";
        return LocalRedirect(back);
    }
}
