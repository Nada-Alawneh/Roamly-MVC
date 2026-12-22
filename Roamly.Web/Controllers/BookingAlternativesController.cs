using System.Data;
using System.Text.Json;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Roamly.Web.Data;
using Roamly.Web.Data.Entities;
using Roamly.Web.Services.Catalog;

namespace Roamly.Web.Controllers;

[Authorize(Roles = "Traveler,Supplier,Agency,Admin")]
[AutoValidateAntiforgeryToken]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
[Route("booking-alternatives")]
public sealed class BookingAlternativesController(RoamlyDbContext db, UserManager<RoamlyIdentityUser> users) : Controller
{
    public sealed record Entry(Guid BookingId, string Title, DateOnly Date, string? Status, DateTime? ProposedUtc);
    public sealed record Alternative(string Before, string After);
    public sealed record EntryPage(Booking Booking, List<BookingRevision> History, bool CanPropose, bool CanDecide, string Original);

    [HttpGet("")]
    public async Task<IActionResult> Index(CancellationToken ct)
    {
        var actor = await Actor(ct);
        if (actor is null) return Forbid();
        var admin = User.IsInRole("Admin");
        var entries = await (from booking in Visible(actor.Value)
            let latest = db.BookingRevisions.Where(row => row.BookingId == booking.BookingId)
                .OrderByDescending(row => row.CreatedUtc).ThenByDescending(row => row.Id).FirstOrDefault()
            where admin ? latest != null && latest.Status != "Accepted" :
                booking.Status == "Confirmed" || latest != null ||
                (booking.ServiceId == null && booking.Status == "PendingPayment" && booking.PaymentExpiresUtc > DateTime.UtcNow)
            orderby (latest != null ? latest.CreatedUtc : booking.CreatedUtc) descending
            select new Entry(booking.BookingId, booking.OfferTitle, booking.ServiceDate,
                latest == null ? null : latest.Status, latest == null ? null : latest.CreatedUtc)).ToListAsync(ct);
        return View(entries);
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> Detail(Guid id, CancellationToken ct)
    {
        var actor = await Actor(ct);
        if (actor is null) return Forbid();
        var booking = await Visible(actor.Value).Include(row => row.CurrencyCodeNavigation).SingleOrDefaultAsync(row => row.BookingId == id, ct);
        if (booking is null) return NotFound();
        var history = await History(id).ToListAsync(ct);
        if (User.IsInRole("Admin") && history.Count == 0) return NotFound();
        var pending = history.Any(row => row.Status == "Pending");
        var active = Active(booking, DateTime.UtcNow);
        return View(new EntryPage(booking, history, IsPartner(actor.Value, booking) && active && !pending,
            User.IsInRole("Traveler") && booking.TravelerId == actor && pending && active, Original(booking)));
    }

    [Authorize(Roles = "Supplier,Agency")]
    [HttpPost("{id:guid}/propose")]
    public async Task<IActionResult> Propose(Guid id, string? replacement, string? reason, CancellationToken ct)
    {
        var actor = await Actor(ct);
        if (actor is null) return Forbid();
        if (replacement?.Trim() is not { Length: > 0 and <= 4000 } proposed ||
            reason?.Trim() is not { Length: > 0 and <= 500 } explanation)
            return Notice(id, "Enter the proposed arrangements and reason.", false);

        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        var booking = await Visible(actor.Value).SingleOrDefaultAsync(row => row.BookingId == id, ct);
        if (booking is null || !IsPartner(actor.Value, booking)) return NotFound();
        if (!Active(booking, DateTime.UtcNow) || await History(id).AnyAsync(row => row.Status == "Pending", ct))
            return Notice(id, "This booking already has a pending alternative or is no longer active.", false);
        var accepted = await History(id).FirstOrDefaultAsync(row => row.Status == "Accepted", ct);
        var current = accepted is null ? Original(booking) : Read(accepted.TermsJson)?.After ?? Original(booking);
        if (string.Equals(current.Trim(), proposed, StringComparison.Ordinal))
            return Notice(id, "Describe what will change in the replacement.", false);

        db.BookingRevisions.Add(new BookingRevision
        {
            Id = Guid.NewGuid(), BookingId = id, ProposedById = actor.Value, Reason = explanation,
            TermsJson = JsonSerializer.Serialize(new Alternative(current, proposed), JsonSerializerOptions.Web), Status = "Pending"
        });
        try
        {
            await db.SaveChangesAsync(ct);
            await transaction.CommitAsync(ct);
        }
        catch (DbUpdateException error) when (error.InnerException is Microsoft.Data.SqlClient.SqlException { Number: 1205 or 2601 or 2627 })
        {
            return Notice(id, "Another proposal was submitted. Review the latest alternative.", false);
        }
        return Notice(id, "Alternative sent to the traveler.", true);
    }

    [Authorize(Roles = "Traveler")]
    [HttpPost("{id:guid}/decide")]
    public async Task<IActionResult> Decide(Guid id, Guid revisionId, string? decision, CancellationToken ct)
    {
        var actor = await Actor(ct);
        if (actor is null) return Forbid();
        if (decision is not ("Accepted" or "Declined")) return BadRequest();
        var now = DateTime.UtcNow;
        var owned = Visible(actor.Value).Where(booking => booking.BookingId == id &&
            (booking.Status == "Confirmed" || (booking.ServiceId == null && booking.Status == "PendingPayment" && booking.PaymentExpiresUtc > now)));
        var updated = await db.BookingRevisions.Where(row => row.BookingId == id && row.Id == revisionId && row.Status == "Pending" &&
            owned.Any(booking => booking.BookingId == row.BookingId))
            .ExecuteUpdateAsync(set => set.SetProperty(row => row.Status, decision).SetProperty(row => row.DecidedUtc, now), ct);
        return Notice(id, updated == 0 ? "This alternative is no longer open for a decision." :
            decision == "Accepted" ? "Alternative accepted. The new arrangements now apply." :
            "Alternative declined. Your current arrangements still apply, and the case is visible to Roamly.", updated == 1);
    }

    private IQueryable<Booking> Visible(Guid actor) => db.Bookings.AsNoTracking().Where(row => User.IsInRole("Admin") ||
        (User.IsInRole("Traveler") ? row.TravelerId == actor : row.PartnerId == actor));

    private IOrderedQueryable<BookingRevision> History(Guid id) => db.BookingRevisions.AsNoTracking()
        .Where(row => row.BookingId == id).OrderByDescending(row => row.CreatedUtc).ThenByDescending(row => row.Id);

    private async Task<Guid?> Actor(CancellationToken ct)
    {
        var user = await users.GetUserAsync(User);
        if (user is null) return null;
        var account = await db.Accounts.AsNoTracking().SingleOrDefaultAsync(row => row.AccountId == user.AccountId && !row.IsSuspended, ct);
        return account is not null && User.IsInRole(account.RoleCode) ? user.AccountId : null;
    }

    private bool IsPartner(Guid actor, Booking booking) =>
        booking.PartnerId == actor && (User.IsInRole("Supplier") || User.IsInRole("Agency"));

    private static bool Active(Booking booking, DateTime now) =>
        booking.Status == "Confirmed" || (booking.ServiceId == null && booking.Status == "PendingPayment" && booking.PaymentExpiresUtc > now);

    private IActionResult Notice(Guid id, string message, bool success)
    {
        TempData[success ? "HostingNotice" : "HostingError"] = message;
        return RedirectToAction(nameof(Detail), new { id });
    }

    public static Alternative? Read(string json)
    {
        try { return JsonSerializer.Deserialize<Alternative>(json, JsonSerializerOptions.Web); }
        catch (JsonException) { return null; }
    }

    private static string Original(Booking booking)
    {
        if (booking.CustomOfferId != null && PackageChangeService.ReadTerms(booking.TermsSnapshotJson) is { } terms)
            return $"{terms.Start:yyyy-MM-dd} through {terms.End:yyyy-MM-dd}\nPickup: {terms.Pickup}\nAccommodation: {terms.Hotel}\nTransport: {terms.Transport}\n{terms.Itinerary}";
        using var document = JsonDocument.Parse(booking.TermsSnapshotJson);
        return document.RootElement.ValueKind == JsonValueKind.Object &&
            (document.RootElement.TryGetProperty("Details", out var detail) || document.RootElement.TryGetProperty("details", out detail)) &&
            detail.ValueKind == JsonValueKind.String ? detail.GetString() ?? booking.OfferTitle : booking.OfferTitle;
    }
}
