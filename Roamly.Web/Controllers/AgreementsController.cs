using System.Security.Cryptography;
using System.Text;
using System.Data;
using System.Text.Json;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Roamly.Web.Data;
using Roamly.Web.Data.Entities;
using Roamly.Web.Services.Agreements;

namespace Roamly.Web.Controllers;

[Authorize(Roles = "Traveler,Supplier,Agency,Host,Admin")]
[AutoValidateAntiforgeryToken]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
[Route("agreements")]
public sealed class AgreementsController(RoamlyDbContext db, UserManager<RoamlyIdentityUser> users,
    AgreementTerms agreements) : Controller
{
    public sealed record Signer(Guid Id, string Name);
    public sealed record Page(string Kind, Guid Id, string Heading, string Terms, string BackLink,
        List<Signer> Signers, List<AgreementSignature> Signatures, bool CanSign, string TermsVersion,
        bool BeforePayment, bool PaymentRequiredForService, bool CanPay, string? TermsArabic);
    private sealed record Point(int X, int Y);

    [HttpGet("{kind}/{id:guid}")]
    public async Task<IActionResult> Index(string kind, Guid id, CancellationToken ct)
    {
        var actor = await Actor(ct);
        if (actor is null) return Forbid();
        var doc = await agreements.Find(kind, id, actor.AccountId, ct);
        if (doc is null) return NotFound();
        var signatures = await db.AgreementSignatures.AsNoTracking().Where(row => row.AgreementKind == kind && row.AgreementId == id)
            .OrderBy(row => row.SignedUtc).ToListAsync(ct);
        var parties = await db.Accounts.AsNoTracking().Where(row => row.AccountId == doc.First || row.AccountId == doc.Second)
            .Select(row => new Signer(row.AccountId, row.DisplayName)).ToListAsync(ct);
        var terms = signatures.FirstOrDefault()?.Terms ?? doc.Terms;
        return View(new Page(kind, id, doc.Heading, terms, doc.BackLink, parties, signatures,
            doc.CanSign && terms == doc.Terms && signatures.All(row => row.SignerId != actor.AccountId), VersionOf(terms),
            doc.BeforePayment, doc.PaymentRequiredForService, doc.BeforePayment && doc.First == actor.AccountId &&
                signatures.Any(row => row.SignerId == doc.First) && signatures.Any(row => row.SignerId == doc.Second),
            terms == doc.Terms ? doc.TermsArabic : null));
    }

    [HttpPost("{kind}/{id:guid}")]
    [RequestSizeLimit(150000)]
    public async Task<IActionResult> Sign(string kind, Guid id, string? ink, string? acknowledged, string? termsVersion, CancellationToken ct)
    {
        var actor = await Actor(ct);
        if (actor is null) return Forbid();
        var strokes = Parse(ink);
        if (acknowledged != "yes" || strokes is null)
        {
            TempData["HostingError"] = "Draw your signature and confirm you reviewed the agreement.";
            return RedirectToAction(nameof(Index), new { kind, id });
        }

        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        var key = $"roamly-signature:{kind}:{id}";
        await db.Database.ExecuteSqlInterpolatedAsync($"""
            DECLARE @result int;
            EXEC @result = sp_getapplock @Resource = {key}, @LockMode = 'Exclusive', @LockOwner = 'Transaction', @LockTimeout = 5000;
            IF @result < 0 THROW 51072, 'Agreement is busy.', 1;
            """, ct);
        var doc = await agreements.Find(kind, id, actor.AccountId, ct);
        if (doc is null || !doc.CanSign) return NotFound();
        var signatures = await db.AgreementSignatures.AsNoTracking().Where(row => row.AgreementKind == kind && row.AgreementId == id).ToListAsync(ct);
        if (signatures.Any(row => row.SignerId == actor.AccountId)) return RedirectToAction(nameof(Index), new { kind, id });
        if (termsVersion != VersionOf(doc.Terms) || signatures.Any(row => row.Terms != doc.Terms))
        {
            TempData["HostingError"] = "Agreement terms changed. Review the change with the other party.";
            return RedirectToAction(nameof(Index), new { kind, id });
        }
        db.AgreementSignatures.Add(new AgreementSignature
        {
            AgreementKind = kind, AgreementId = id, SignerId = actor.AccountId, SignerName = actor.DisplayName,
            Terms = doc.Terms, InkJson = JsonSerializer.Serialize(strokes, JsonSerializerOptions.Web), SignedUtc = DateTime.UtcNow
        });
        if (doc.BeforePayment && signatures.Count == 1)
            ServiceBookingSignatures.Notify(db, doc.First, id, "ready",
                "Both signatures are saved. You can now pay for your service booking.", $"/checkout/bookings/{id}");
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
        TempData["HostingNotice"] = "Signature saved.";
        return RedirectToAction(nameof(Index), new { kind, id });
    }

    private static string VersionOf(string terms) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(terms)));

    private static List<List<Point>>? Parse(string? ink)
    {
        if (ink is not { Length: > 0 and <= 50000 }) return null;
        try
        {
            var strokes = JsonSerializer.Deserialize<List<List<Point>>>(ink, JsonSerializerOptions.Web);
            if (strokes is not { Count: > 0 and <= 30 } || strokes.Any(stroke => stroke is not { Count: >= 2 })) return null;
            var points = strokes.SelectMany(row => row).ToList();
            return points.Count is >= 2 and <= 1800 && points.All(p => p is { X: >= 0 and <= 1000, Y: >= 0 and <= 1000 }) &&
                strokes.Any(stroke => stroke.Max(p => p.X) - stroke.Min(p => p.X) >= 10 || stroke.Max(p => p.Y) - stroke.Min(p => p.Y) >= 10)
                ? strokes : null;
        }
        catch (JsonException) { return null; }
    }

    private async Task<Account?> Actor(CancellationToken ct)
    {
        var identity = await users.GetUserAsync(User);
        if (identity is null || identity.MustChangePassword) return null;
        var actor = await db.Accounts.AsNoTracking().SingleOrDefaultAsync(row => row.AccountId == identity.AccountId && !row.IsSuspended, ct);
        return actor is not null && User.IsInRole(actor.RoleCode) ? actor : null;
    }
}
