using System.Globalization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Roamly.Web.Data;
using Roamly.Web.Data.Entities;
using Roamly.Web.Services.Catalog;
using Roamly.Web.Services.Hosting;
using Roamly.Web.Services.Payments;

namespace Roamly.Web.Controllers;

[Authorize(Roles = "Agency,Traveler")]
[AutoValidateAntiforgeryToken]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
[Route("package-changes")]
public sealed class PackageChangesController(RoamlyDbContext db, UserManager<RoamlyIdentityUser> users,
    PackageChangeService changes, PaymentEnvironment payments) : Controller
{
    public sealed record PackagePreview(Guid Id, string Title, string Agency, DateOnly? Start, DateOnly? End, short? Capacity, string? Audience, string? TitleArabic);
    public sealed record ThreadEntry(Guid Id, string Package, string OtherParty, string? PackageArabic);
    public sealed record ThreadPage(Guid Id, bool Agency, PackagePreview Package,
        List<ConversationAccess.ChatLine> Messages, List<PackageChangeService.OfferCard> Offers);
    public sealed record Proposal(short PartySize, string? Origin, string? Total, int ValidHours,
        DateOnly Start, DateOnly End, string? Pickup, string? Hotel, string? Transport, string? Itinerary);
    public sealed record Reservation(Booking Booking, PackageChangeService.Terms Terms);

    [HttpGet("")]
    public async Task<IActionResult> Index(CancellationToken ct)
    {
        var actor = await Actor(ct);
        if (actor is null) return Forbid();
        return View(await changes.Threads(actor.AccountId, actor.RoleCode == "Agency").AsNoTracking()
            .OrderByDescending(thread => thread.StartedUtc)
            .Select(thread => new ThreadEntry(thread.ConversationId, thread.Package!.Title,
                thread.ConversationParticipants.Where(row => row.AccountId != actor.AccountId)
                    .Select(row => row.Account.DisplayName).FirstOrDefault() ?? "Roamly", thread.Package.TitleArabic))
            .ToListAsync(ct));
    }

    [Authorize(Roles = "Traveler")]
    [HttpGet("start/{packageId:guid}")]
    public async Task<IActionResult> Start(Guid packageId, CancellationToken ct)
    {
        var actor = await Actor(ct);
        if (actor is null) return Forbid();
        var package = await AgencyPackageAvailability.Published(db, DateTime.UtcNow).AsNoTracking().Where(row => row.PackageId == packageId)
            .Select(row => new PackagePreview(row.PackageId, row.Title, row.Agency.BusinessName, row.StartDate, row.EndDate, row.Capacity, row.Audience, row.TitleArabic))
            .SingleOrDefaultAsync(ct);
        return package is null ? NotFound() : View(package);
    }

    [Authorize(Roles = "Traveler")]
    [HttpPost("start/{packageId:guid}")]
    public async Task<IActionResult> StartRequest(Guid packageId, string? body, CancellationToken ct)
    {
        var actor = await Actor(ct);
        if (actor is null) return Forbid();
        if (!Valid(body, 2000))
        {
            TempData["HostingError"] = "Describe the change you want in up to 2,000 characters.";
            return RedirectToAction(nameof(Start), new { packageId });
        }
        var id = await changes.StartAsync(packageId, actor.AccountId, body!.Trim(), ct);
        return id is null ? NotFound() : RedirectToAction(nameof(Thread), new { id });
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> Thread(Guid id, CancellationToken ct)
    {
        var actor = await Actor(ct);
        if (actor is null) return Forbid();
        var agency = actor.RoleCode == "Agency";
        var allowed = ConversationAccess.For(db, actor.AccountId, actor.RoleCode);
        var package = await changes.Threads(actor.AccountId, agency)
            .Where(thread => thread.ConversationId == id && allowed.Any(member => member.ConversationId == thread.ConversationId))
            .Select(thread => new PackagePreview(thread.Package!.PackageId, thread.Package.Title, thread.Package.Agency.BusinessName,
                thread.Package.StartDate, thread.Package.EndDate, thread.Package.Capacity, thread.Package.Audience, thread.Package.TitleArabic)).SingleOrDefaultAsync(ct);
        if (package is null) return NotFound();
        var messages = await ConversationAccess.ReadAsync(db, actor.AccountId, id, ct);
        return View(new ThreadPage(id, agency, package, messages, await changes.OffersAsync(id, ct)));
    }

    [HttpPost("{id:guid}/messages")]
    public async Task<IActionResult> Message(Guid id, string? body, CancellationToken ct)
    {
        var actor = await Actor(ct);
        if (actor is null) return Forbid();
        if (!await changes.Threads(actor.AccountId, actor.RoleCode == "Agency").AnyAsync(row => row.ConversationId == id, ct))
            return NotFound();
        if (!await ConversationAccess.For(db, actor.AccountId, actor.RoleCode).AnyAsync(row => row.ConversationId == id, ct))
            return NotFound();
        if (Valid(body,2000))
        {
            db.Messages.Add(new Message { ConversationId = id, SenderId = actor.AccountId, Body = body!.Trim() });
            await db.SaveChangesAsync(ct);
        }
        else TempData["HostingError"] = "Enter a message of up to 2,000 characters.";
        return RedirectToAction(nameof(Thread), new { id });
    }

    [Authorize(Roles = "Agency")]
    [HttpPost("{id:guid}/offer")]
    public async Task<IActionResult> Propose(Guid id, Proposal input, CancellationToken ct)
    {
        var actor = await Actor(ct);
        if (actor is null) return Forbid();
        if (!await changes.Threads(actor.AccountId, true).AnyAsync(row => row.ConversationId == id, ct)) return NotFound();
        var today = DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, HostingService.JordanTime));
        if (!ModelState.IsValid || input.PartySize is < 1 or > 100 || input.Origin is not ("Local" or "Inbound") ||
            input.ValidHours is < 1 or > 168 || input.Start < today || input.End < input.Start ||
            input.End.DayNumber - input.Start.DayNumber >= 30 || !Valid(input.Pickup,200) || !Valid(input.Hotel,500) ||
            !Valid(input.Transport,500) || !Valid(input.Itinerary,4000) ||
            !decimal.TryParse(input.Total, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var total) ||
            total is <= 0 or > 100000 || decimal.Truncate(total * 1000) != total * 1000)
            return Notice(id, "Check the total price, dates, group size and travel arrangements.", false);

        var terms = new PackageChangeService.Terms(input.Start, input.End, input.Pickup!.Trim(), input.Hotel!.Trim(),
            input.Transport!.Trim(), input.Itinerary!.Trim());
        var sent = await changes.ProposeAsync(actor.AccountId, id, input.PartySize, input.Origin, (long)(total * 1000),
            input.ValidHours, terms, ct);
        return Notice(id, sent ? "Private offer sent." : "The offer could not be sent. Check that the package still has enough seats. If it has confirmed activities, keep its dates and group size and a total that covers them. Also check for an offer already accepted.", sent);
    }

    [Authorize(Roles = "Traveler")]
    [HttpPost("{id:guid}/accept")]
    public async Task<IActionResult> Accept(Guid id, Guid offerId, CancellationToken ct)
    {
        var actor = await Actor(ct);
        if (actor is null) return Forbid();
        // Accepting is the reservation: the next step is the agreement, as with every other booking.
        return await changes.AcceptAsync(actor.AccountId, id, offerId, ct) ? await Book(id, offerId, ct)
            : Notice(id, "This offer expired or changed. Ask the agency for an updated offer.", false);
    }

    [Authorize(Roles = "Traveler")]
    [HttpPost("{id:guid}/book")]
    public async Task<IActionResult> Book(Guid id, Guid offerId, CancellationToken ct)
    {
        var actor = await Actor(ct);
        if (actor is null) return Forbid();
        Guid? bookingId;
        try
        {
            bookingId = await changes.BookAsync(actor.AccountId, id, offerId,
                payments.IsSimulation(HttpContext) || payments.IsJoPaccSandbox(HttpContext), ct);
        }
        catch (Microsoft.Data.SqlClient.SqlException error) when (error.Number is 51070 or 1205)
        {
            return Notice(id, "The package is busy. Try the reservation again.", false);
        }
        if (bookingId is null) return Notice(id, "This offer is no longer available for reservation.", false);
        return await db.Bookings.AnyAsync(row => row.BookingId == bookingId && row.Status == "PendingPayment", ct)
            ? LocalRedirect($"/agreements/booking/{bookingId}") : RedirectToAction(nameof(Booking), new { bookingId });
    }

    [Authorize(Roles = "Traveler")]
    [HttpGet("reservation/{bookingId:guid}")]
    public async Task<IActionResult> Booking(Guid bookingId, CancellationToken ct)
    {
        var actor = await Actor(ct);
        if (actor is null) return Forbid();
        var booking = await db.Bookings.AsNoTracking().Include(row => row.CurrencyCodeNavigation).Include(row => row.CustomPackageOffer)
            .SingleOrDefaultAsync(row => row.BookingId == bookingId && row.TravelerId == actor.AccountId && row.CustomOfferId != null, ct);
        await this.ShowArabicTitles(db, [bookingId], ct);
        return booking is not null && PackageChangeService.ReadTerms(booking.TermsSnapshotJson) is { } terms
            ? View(new Reservation(booking, terms)) : NotFound();
    }

    private async Task<Account?> Actor(CancellationToken ct)
    {
        var user = await users.GetUserAsync(User);
        if (user is null) return null;
        var role = User.IsInRole("Agency") ? "Agency" : "Traveler";
        return await db.Accounts.AsNoTracking().SingleOrDefaultAsync(row =>
            row.AccountId == user.AccountId && row.RoleCode == role && !row.IsSuspended, ct);
    }

    private IActionResult Notice(Guid id, string text, bool success)
    {
        TempData[success ? "HostingNotice" : "HostingError"] = text;
        return RedirectToAction(nameof(Thread), new { id });
    }

    private static bool Valid(string? text, int maxLength) => text?.Trim() is { Length: > 0 } value && value.Length <= maxLength;
}
