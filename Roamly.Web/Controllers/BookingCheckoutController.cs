using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Roamly.Web.Data;
using Roamly.Web.Data.Entities;
using Roamly.Web.Services.Payments;
using Roamly.Web.Services.Agreements;
using Roamly.Web.Services.Catalog;

namespace Roamly.Web.Controllers;

[Authorize(Roles = "Traveler")]
[AutoValidateAntiforgeryToken]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
[Route("checkout/bookings")]
public sealed class BookingCheckoutController(RoamlyDbContext db, UserManager<RoamlyIdentityUser> users,
    PaymentEnvironment mode, JoPaccSandboxCheckout gateway, SimulatedBookingPayment simulator) : Controller
{
    public sealed record Page(Booking Booking, JoPaccCheckoutAttempt? Attempt, bool Sandbox, bool Simulation, bool CanRetry, Guid? Receipt);
    private bool Sandbox => mode.IsJoPaccSandbox(HttpContext);
    private bool Simulation => mode.IsSimulation(HttpContext);

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> Index(Guid id, CancellationToken ct)
    {
        var actor = await Traveler(ct);
        if (actor is null) return Forbid();
        var booking = await db.Bookings.AsNoTracking().Include(row => row.CurrencyCodeNavigation)
            .SingleOrDefaultAsync(row => row.BookingId == id && row.TravelerId == actor, ct);
        if (booking is null) return NotFound();
        if (booking.PaymentMode == "None" || (!Simulation && !Sandbox)) return LocalRedirect("/jordan/my-trips");
        if (ServiceBookingSignatures.IsOpen(booking, DateTime.UtcNow) &&
            !await ServiceBookingSignatures.BothSignedAsync(db, booking, ct))
            return LocalRedirect($"/agreements/booking/{id}");
        var retry = Simulation && await db.BookingPayouts.AnyAsync(row => row.BookingId == id && row.Status == "Failed" &&
            db.PaymentShares.Any(share => share.BookingId == id && share.ProviderCode == "JoPACC-Simulation"), ct);
        await this.ShowArabicTitles(db, [id], ct);
        return View(new Page(booking, await db.JoPaccCheckoutAttempts.AsNoTracking().SingleOrDefaultAsync(row => row.BookingId == id, ct),
            Sandbox, Simulation, retry, await db.PaymentShares.AsNoTracking()
                .Where(row => row.BookingId == id && row.PayerId == actor && row.PaidUtc != null)
                .Select(row => (Guid?)row.ShareId).FirstOrDefaultAsync(ct)));
    }

    [HttpPost("{id:guid}/sandbox")]
    public async Task<IActionResult> Start(Guid id, CancellationToken ct) => await Gateway(id, false, ct);

    [HttpPost("{id:guid}/status")]
    public async Task<IActionResult> Status(Guid id, CancellationToken ct) => await Gateway(id, true, ct);

    [HttpPost("{id:guid}/simulation")]
    public async Task<IActionResult> Simulate(Guid id, string scenario, CancellationToken ct)
    {
        if (!Simulation) return NotFound();
        var actor = await Traveler(ct);
        if (actor is null) return Forbid();
        try { return Outcome(id, await simulator.Pay(id, actor.Value, scenario, ct)); }
        catch (Microsoft.Data.SqlClient.SqlException error) when (error.Number is 51071 or 50104 or 1205)
        { return Outcome(id, "Closed"); }
    }

    private async Task<IActionResult> Gateway(Guid id, bool refresh, CancellationToken ct)
    {
        if (!Sandbox) return NotFound();
        var actor = await Traveler(ct);
        if (actor is null) return Forbid();
        try { return Outcome(id, refresh ? await gateway.Refresh(id, actor.Value, ct) : await gateway.Start(id, actor.Value, ct)); }
        catch (Microsoft.Data.SqlClient.SqlException error) when (error.Number is 51071 or 1205)
        { return Outcome(id, "GatewayUnavailable"); }
    }

    private IActionResult Outcome(Guid id, string code)
    {
        if (code == "Missing") return NotFound();
        if (code == "AwaitingSignatures")
        {
            TempData["HostingNotice"] = "Both signatures are required before payment.";
            return LocalRedirect($"/agreements/booking/{id}");
        }
        if (code is "Confirmed" or "Submitted")
            TempData["HostingNotice"] = code == "Confirmed" ? "Payment recorded. Your booking is confirmed." : "JoPACC sandbox request recorded. Settlement is unverified.";
        else TempData["HostingError"] = code switch
        {
            "Declined" => "The payment was declined. The reservation is still pending.",
            "Abandoned" => "The checkout was abandoned. The reservation remains available until its hold ends.",
            "Mismatch" => "Payment details did not match. The reservation was not confirmed.",
            "AllocationUnavailable" => "The agreed dates, group size or amounts need review before payment.",
            "GatewayPending" => "This reservation already has a JoPACC sandbox request.",
            "GatewayUnavailable" => "The JoPACC sandbox could not verify this request. Try again.",
            _ => "This reservation is closed for payment."
        };
        return RedirectToAction(nameof(Index), new { id });
    }

    private async Task<Guid?> Traveler(CancellationToken ct)
    {
        var identity = await users.GetUserAsync(User);
        if (identity is null) return null;
        return await db.Accounts.AnyAsync(row => row.AccountId == identity.AccountId && row.RoleCode == "Traveler" && !row.IsSuspended, ct)
            ? identity.AccountId : null;
    }
}
