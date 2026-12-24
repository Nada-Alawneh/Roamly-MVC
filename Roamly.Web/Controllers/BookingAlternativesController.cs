using System.Data;
using System.Text.Json;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Roamly.Web.Data;
using Roamly.Web.Data.Entities;
using Roamly.Web.Services.Catalog;
using Roamly.Web.Services.Hosting;

namespace Roamly.Web.Controllers;

[Authorize(Roles = "Traveler,Supplier,Agency,Admin")]
[AutoValidateAntiforgeryToken]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
[Route("booking-alternatives")]
public sealed class BookingAlternativesController(RoamlyDbContext db, UserManager<RoamlyIdentityUser> users) : Controller
{
    public sealed record Entry(Guid BookingId, string Title, DateOnly Date, string? Status, DateTime? ProposedUtc);
    // The dates are set only when the partner proposes moving a direct service booking to another day.
    public sealed record Alternative(string Before, string After, DateOnly? BeforeDate = null, DateOnly? AfterDate = null);
    public sealed record EntryPage(Booking Booking, List<BookingRevision> History, bool CanPropose, bool CanDecide, bool CanMoveDate,
        string Original, string? OriginalArabic, DateOnly Today);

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
        await this.ShowArabicTitles(db, entries.Select(row => row.BookingId), ct);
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
        var canPropose = IsPartner(actor.Value, booking) && active && !pending;
        await this.ShowArabicTitles(db, [id], ct);
        return View(new EntryPage(booking, history, canPropose,
            User.IsInRole("Traveler") && booking.TravelerId == actor && pending && active, canPropose && await CanMoveDate(booking, ct),
            Original(booking), OriginalArabic(booking), Today));
    }

    [Authorize(Roles = "Supplier,Agency")]
    [HttpPost("{id:guid}/propose")]
    public async Task<IActionResult> Propose(Guid id, string? replacement, string? reason, DateOnly? date, CancellationToken ct)
    {
        var actor = await Actor(ct);
        if (actor is null) return Forbid();
        if (!ModelState.IsValid) return Notice(id, "Choose a valid new date.", false);
        replacement = replacement?.Trim();
        if (reason?.Trim() is not { Length: > 0 and <= 500 } explanation || replacement?.Length > 4000 ||
            (string.IsNullOrEmpty(replacement) && date is null))
            return Notice(id, "Enter the proposed arrangements and reason.", false);

        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        var booking = await Visible(actor.Value).SingleOrDefaultAsync(row => row.BookingId == id, ct);
        if (booking is null || !IsPartner(actor.Value, booking)) return NotFound();
        if (!Active(booking, DateTime.UtcNow) || await History(id).AnyAsync(row => row.Status == "Pending", ct))
            return Notice(id, "This booking already has a pending alternative or is no longer active.", false);
        var accepted = await History(id).FirstOrDefaultAsync(row => row.Status == "Accepted", ct);
        var current = accepted is null ? Original(booking) : Read(accepted.TermsJson)?.After ?? Original(booking);
        var proposed = string.IsNullOrEmpty(replacement) ? current : replacement;
        if (date == booking.ServiceDate) date = null;
        if (date is null && string.Equals(current.Trim(), proposed.Trim(), StringComparison.Ordinal))
            return Notice(id, "Describe what will change in the replacement.", false);
        if (date is DateOnly moved && await DateProblem(booking, moved, ct) is string problem) return Notice(id, problem, false);

        db.BookingRevisions.Add(new BookingRevision
        {
            Id = Guid.NewGuid(), BookingId = id, ProposedById = actor.Value, Reason = explanation,
            TermsJson = JsonSerializer.Serialize(new Alternative(current, proposed,
                date is null ? null : booking.ServiceDate, date), JsonSerializerOptions.Web), Status = "Pending"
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
        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        var now = DateTime.UtcNow;
        var owned = Visible(actor.Value).Where(booking => booking.BookingId == id &&
            (booking.Status == "Confirmed" || (booking.ServiceId == null && booking.Status == "PendingPayment" && booking.PaymentExpiresUtc > now)));
        if (decision == "Accepted" && await db.BookingRevisions.AsNoTracking().SingleOrDefaultAsync(row => row.Id == revisionId &&
                row.BookingId == id && row.Status == "Pending" && owned.Any(booking => booking.BookingId == row.BookingId), ct) is { } pending &&
            Read(pending.TermsJson)?.AfterDate is DateOnly moved)
        {
            // New reservations take the same lock, so two groups cannot be given the last places on one day.
            var booking = await owned.SingleAsync(ct);
            var key = $"roamly-service:{booking.ServiceId}";
            await db.Database.ExecuteSqlInterpolatedAsync($"""
                DECLARE @result int;
                EXEC @result = sp_getapplock @Resource = {key}, @LockMode = 'Exclusive', @LockOwner = 'Transaction', @LockTimeout = 5000;
                IF @result < 0 THROW 51070, 'Reservation is busy.', 1;
                """, ct);
            if (await DateProblem(booking, moved, ct) is not null)
                return Notice(id, "The proposed date is no longer available. Your current arrangements still apply.", false);
            await db.Bookings.Where(row => row.BookingId == id).ExecuteUpdateAsync(set => set.SetProperty(row => row.ServiceDate, moved), ct);
        }
        var updated = await db.BookingRevisions.Where(row => row.BookingId == id && row.Id == revisionId && row.Status == "Pending" &&
            owned.Any(booking => booking.BookingId == row.BookingId))
            .ExecuteUpdateAsync(set => set.SetProperty(row => row.Status, decision).SetProperty(row => row.DecidedUtc, now), ct);
        if (updated == 1) await transaction.CommitAsync(ct);
        return Notice(id, updated == 0 ? "This alternative is no longer open for a decision." :
            decision == "Accepted" ? "Alternative accepted. The new arrangements now apply." :
            "Alternative declined. Your current arrangements still apply, and the case is visible to Roamly.", updated == 1);
    }

    private IQueryable<Booking> Visible(Guid actor) => db.Bookings.AsNoTracking().Where(row => User.IsInRole("Admin") ||
        (User.IsInRole("Traveler") ? row.TravelerId == actor : row.PartnerId == actor));

    private IOrderedQueryable<BookingRevision> History(Guid id) => db.BookingRevisions.AsNoTracking()
        .Where(row => row.BookingId == id).OrderByDescending(row => row.CreatedUtc).ThenByDescending(row => row.Id);

    private static DateOnly Today => DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, HostingService.JordanTime));

    // Package dates and hosted meals are shared or agreed with a third party, so only a direct service booking can move.
    private async Task<bool> CanMoveDate(Booking booking, CancellationToken ct) => booking is { ServiceId: not null, Status: "Confirmed" } &&
        !await db.HostingRequests.AnyAsync(row => row.ServiceId == booking.ServiceId && row.Status == "Accepted", ct);

    private async Task<string?> DateProblem(Booking booking, DateOnly date, CancellationToken ct)
    {
        if (!await CanMoveDate(booking, ct)) return "The date of this booking cannot be changed here.";
        if (date < Today) return "Choose a valid new date.";
        var now = DateTime.UtcNow;
        var capacity = await db.SupplierServices.Where(row => row.ServiceId == booking.ServiceId).Select(row => row.Capacity).SingleAsync(ct);
        var reserved = await db.Bookings.Where(row => row.ServiceId == booking.ServiceId && row.ServiceDate == date && row.BookingId != booking.BookingId &&
            (row.Status == "Confirmed" || (row.Status == "PendingPayment" && row.PaymentExpiresUtc > now))).SumAsync(row => (int)row.PartySize, ct);
        return reserved + booking.PartySize > capacity ? "There are not enough places left on the new date." : null;
    }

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
        return BookingContent.Read(booking.TermsSnapshotJson).Details ?? booking.OfferTitle;
    }

    private static string? OriginalArabic(Booking booking) =>
        booking.CustomOfferId != null && PackageChangeService.ReadTerms(booking.TermsSnapshotJson) is { } terms
            ? $"{terms.Start:yyyy-MM-dd} حتى {terms.End:yyyy-MM-dd}\nنقطة الالتقاء: {terms.Pickup}\nالإقامة: {terms.Hotel}\nالمواصلات: {terms.Transport}\n{terms.Itinerary}"
            : BookingContent.Read(booking.TermsSnapshotJson).DetailsArabic;
}
