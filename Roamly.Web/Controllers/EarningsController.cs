using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Roamly.Web.Data;
using Roamly.Web.Data.Entities;
using Roamly.Web.Services.Catalog;

namespace Roamly.Web.Controllers;

[Authorize(Roles = "Host,Supplier,Agency")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
[Route("earnings")]
public sealed class EarningsController(RoamlyDbContext db, UserManager<RoamlyIdentityUser> users) : Controller
{
    public sealed record Transfer(Guid BookingId, string Title, long Amount, string Currency, byte Digits, string Status, string? Reference, Guid Id, DateTime CreatedUtc);

    [HttpGet("")]
    public async Task<IActionResult> Index(CancellationToken ct)
    {
        var identity = await users.GetUserAsync(User);
        if (identity is null || !await db.Accounts.AnyAsync(row => row.AccountId == identity.AccountId && !row.IsSuspended, ct))
            return Forbid();
        var records = await (from payout in db.BookingPayouts.AsNoTracking()
            join booking in db.Bookings on payout.BookingId equals booking.BookingId
            join currency in db.Currencies on payout.CurrencyCode equals currency.Code
            where payout.BeneficiaryId == identity.AccountId
            orderby payout.CreatedUtc descending
            select new Transfer(booking.BookingId, booking.OfferTitle, payout.AmountMinor, payout.CurrencyCode, currency.MinorUnitDigits,
                payout.Status, payout.ProviderReference, payout.Id, payout.CreatedUtc)).Take(100).ToListAsync(ct);
        await this.ShowArabicTitles(db, records.Select(row => row.BookingId), ct);
        return View(records);
    }
}
