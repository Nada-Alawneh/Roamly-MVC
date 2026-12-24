using System.Data;
using Microsoft.EntityFrameworkCore;
using Roamly.Web.Data;
using Roamly.Web.Data.Entities;
using Roamly.Web.Services.Agreements;

using Roamly.Web.Services.Email;

namespace Roamly.Web.Services.Payments;

public sealed class SimulatedBookingPayment(RoamlyDbContext db, BookingAllocationService allocations)
{
    public async Task<string> Pay(Guid bookingId, Guid traveler, string scenario, CancellationToken ct)
    {
        // Serialize demo settlement across reservations that might reference the same hosting agreement.
        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        await db.Database.ExecuteSqlRawAsync("""
            DECLARE @result int;
            EXEC @result = sp_getapplock @Resource = 'roamly-demo-payment', @LockMode = 'Exclusive', @LockOwner = 'Transaction', @LockTimeout = 5000;
            IF @result < 0 THROW 51071, 'Checkout is busy.', 1;
            """, ct);
        var booking = await db.Bookings.AsNoTracking().SingleOrDefaultAsync(row => row.BookingId == bookingId && row.TravelerId == traveler, ct);
        if (booking is null) return "Missing";
        var reference = $"demo-capture-{booking.BookingId:N}";
        if (booking.Status == "Confirmed" && await db.PaymentShares.AnyAsync(row => row.BookingId == bookingId &&
            row.ProviderCode == "JoPACC-Simulation" && row.ProviderReference == reference, ct))
        {
            if (scenario == "RetryTransfers")
            {
                var retries = await db.BookingPayouts.Where(row => row.BookingId == bookingId && row.Status == "Failed").ToListAsync(ct);
                foreach (var payout in retries) Settle(payout);
                await db.SaveChangesAsync(ct);
                await tx.CommitAsync(ct);
            }
            return "Confirmed";
        }
        if (booking.Status != "PendingPayment" || booking.PaymentMode != "Full" || booking.PaymentExpiresUtc <= DateTime.UtcNow ||
            booking.PaymentExpiresUtc is null || booking.CurrencyCode != "JOD") return "Closed";
        if (ServiceBookingSignatures.Required(booking) && !await ServiceBookingSignatures.BothSignedAsync(db, booking, ct))
            return "AwaitingSignatures";
        if (scenario is "Declined" or "Abandoned" or "Mismatch") return scenario;
        if (scenario is not ("Success" or "TransferFailure")) return "Invalid";

        var quote = await allocations.Calculate(booking, ct);
        if (quote is null) return "AllocationUnavailable";
        if (await db.Set<JoPaccCheckoutAttempt>().AnyAsync(row => row.BookingId == bookingId, ct)) return "GatewayPending";
        var share = new PaymentShare { ShareId = Guid.NewGuid(), BookingId = bookingId, PayerId = traveler, AmountMinor = booking.GrossMinor };
        db.PaymentShares.Add(share);
        await db.SaveChangesAsync(ct);
        var provider = "JoPACC-Simulation";
        await db.Database.ExecuteSqlInterpolatedAsync($"""
            EXEC roamly.RecordCapturedShare @ShareId = {share.ShareId}, @PayerId = {traveler},
                 @ProviderCode = {provider}, @ProviderReference = {reference},
                 @CurrencyCode = {booking.CurrencyCode}, @AmountMinor = {booking.GrossMinor};
            """, ct);
        if (ServiceBookingSignatures.Required(booking))
            ServiceBookingSignatures.Notify(db, booking.PartnerId, booking.BookingId, "confirmed",
                "The traveler paid. Your service booking is confirmed.", "/supplierDashboard/catalog#supplier-bookings-title");

        var first = true;
        foreach (var item in quote.Allocations)
        {
            var payout = new BookingPayout
            {
                Id = Guid.NewGuid(), BookingId = bookingId, BeneficiaryId = item.AccountId,
                AmountMinor = item.Amount, CurrencyCode = booking.CurrencyCode, Status = "Failed", TransferKey = item.Key
            };
            if (!first || scenario != "TransferFailure") Settle(payout);
            db.BookingPayouts.Add(payout);
            if (payout.Status == "Settled")
                await InvoiceMail.QueueAsync(db, payout.BeneficiaryId, "transfer", payout.Id, booking.OfferTitle, payout.AmountMinor, payout.CurrencyCode, ct);
            first = false;
        }
        await InvoiceMail.QueueAsync(db, traveler, "payment", share.ShareId, booking.OfferTitle, booking.GrossMinor, booking.CurrencyCode, ct);
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
        return "Confirmed";
    }

    private static void Settle(BookingPayout payout)
    {
        payout.Status = "Settled";
        payout.ProviderReference = $"demo-transfer-{payout.Id:N}";
        payout.SettledUtc = DateTime.UtcNow;
    }
}
