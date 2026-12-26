using System.Globalization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Roamly.Web.Data;
using Roamly.Web.Data.Entities;
using Roamly.Web.Services.Catalog;
using Roamly.Web.Services.Payments;

namespace Roamly.Web.Controllers;

[AutoValidateAntiforgeryToken]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
[Route("offers")]
public sealed class ServiceOffersController(RoamlyDbContext db, UserManager<RoamlyIdentityUser> users, ChatOffers offers,
    PaymentEnvironment payments) : Controller
{
    public sealed record Input(DateOnly Date, short Party, string? Total, int ValidHours, string? Note);

    [Authorize(Roles = "Supplier")]
    [HttpGet("new/{conversation:guid}")]
    public async Task<IActionResult> New(Guid conversation, CancellationToken ct)
    {
        if (await Actor("Supplier", ct) is not { } actor) return Forbid();
        return await offers.FormAsync(actor.AccountId, conversation, ct) is { } form ? View(form) : NotFound();
    }

    [Authorize(Roles = "Supplier")]
    [HttpPost("new/{conversation:guid}")]
    public async Task<IActionResult> Send(Guid conversation, Input input, CancellationToken ct)
    {
        if (await Actor("Supplier", ct) is not { } actor) return Forbid();
        if (await offers.FormAsync(actor.AccountId, conversation, ct) is not { } form) return NotFound();
        var note = input.Note?.Trim();
        string? problem = !decimal.TryParse(input.Total, NumberStyles.Number, CultureInfo.InvariantCulture, out var total) || total is <= 0 or > 100000
                ? "Enter the total price for the group."
            : note is not { Length: > 0 and <= 1000 } ? "Write what the traveler gets, in up to 1,000 characters."
            : input.ValidHours is not (24 or 48 or 72 or 168) ? "Choose how long the offer is valid."
            : null;
        problem ??= await offers.SendAsync(actor.AccountId, form, input.Date, input.Party, (long)(total * 1000), input.ValidHours, note!,
            actor.PreferredLanguage == "ar" ? "بعتلك عرض خاص. بتقدر تحجزه من هون." : "I sent you a private offer. You can reserve it here.", ct);
        if (problem is not null)
        {
            TempData["HostingError"] = problem;
            return RedirectToAction(nameof(New), new { conversation });
        }
        TempData["HostingNotice"] = "Private offer sent.";
        return LocalRedirect($"/inbox/{conversation}");
    }

    [Authorize(Roles = "Traveler")]
    [HttpPost("{id:guid}/reserve")]
    public async Task<IActionResult> Reserve(Guid id, CancellationToken ct)
    {
        if (await Actor("Traveler", ct) is not { } actor) return Forbid();
        var conversation = await db.ServiceOffers.Where(row => row.Id == id && row.TravelerId == actor.AccountId)
            .Select(row => (Guid?)row.ConversationId).SingleOrDefaultAsync(ct);
        if (conversation is null) return NotFound();
        Guid? booking = null;
        try
        {
            booking = await offers.ReserveAsync(actor.AccountId, id, payments.IsSimulation(HttpContext) || payments.IsJoPaccSandbox(HttpContext), ct);
        }
        catch (Microsoft.Data.SqlClient.SqlException error) when (error.Number is 51070 or 1205) { }
        if (booking is null)
        {
            TempData["HostingError"] = "This offer is no longer available. Ask the supplier for a new one.";
            return LocalRedirect($"/inbox/{conversation}");
        }
        return await db.Bookings.AnyAsync(row => row.BookingId == booking && row.Status == "PendingPayment", ct)
            ? LocalRedirect($"/agreements/booking/{booking}") : LocalRedirect("/jordan/my-trips");
    }

    private async Task<Account?> Actor(string role, CancellationToken ct)
    {
        var user = await users.GetUserAsync(User);
        return user is null ? null : await db.Accounts.AsNoTracking()
            .SingleOrDefaultAsync(row => row.AccountId == user.AccountId && row.RoleCode == role && !row.IsSuspended, ct);
    }
}
