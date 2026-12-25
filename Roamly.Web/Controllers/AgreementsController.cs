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
using Roamly.Web.Services.Catalog;

namespace Roamly.Web.Controllers;

[Authorize(Roles = "Traveler,Supplier,Agency,Host,Admin")]
[AutoValidateAntiforgeryToken]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
[Route("agreements")]
public sealed class AgreementsController(RoamlyDbContext db, UserManager<RoamlyIdentityUser> users,
    AgreementTerms agreements, Roamly.Web.Services.Payments.PaymentEnvironment mode) : Controller
{
    public sealed record Signer(Guid Id, string Name);
    public sealed record Page(string Kind, Guid Id, string Heading, string Terms, string BackLink,
        List<Signer> Signers, List<AgreementSignature> Signatures, bool CanSign, string TermsVersion,
        bool BeforePayment, bool SigningClosed, bool WithAgency, bool CanPay, string? TermsArabic,
        BookingDesk.Facts? Booking = null);
    public sealed record WaitingAgreement(string Kind, Guid Id, string Title, string? TitleArabic, string Other, bool OtherSigned, string Terms, string TermsArabic, string Version,
        Guid Group, string? GroupTitle, string? GroupArabic);
    private sealed record Point(int X, int Y);

    [HttpGet("{kind}/{id:guid}")]
    public async Task<IActionResult> Index(string kind, Guid id, CancellationToken ct)
    {
        var actor = await Actor(ct);
        if (actor is null) return Forbid();
        var doc = await agreements.Find(kind, id, actor.AccountId, ct);
        var facts = kind == "booking" ? await BookingDesk.Find(db, id, actor.AccountId, mode.IsSimulation(HttpContext), ct) : null;
        // A booking that ended before both sides signed has no agreement to read: its list still says what happened.
        if (doc is null && facts is not null)
            return LocalRedirect((User.IsInRole("Traveler") ? "/jordan/my-trips" : User.IsInRole("Supplier") ? "/supplier/bookings" : "/agency/bookings") + $"#booking-{id}");
        if (doc is null) return NotFound();
        if (facts is not null) await this.ShowArabicTitles(db, [id], ct);
        var signatures = await db.AgreementSignatures.AsNoTracking().Where(row => row.AgreementKind == kind && row.AgreementId == id)
            .OrderBy(row => row.SignedUtc).ToListAsync(ct);
        var parties = await db.Accounts.AsNoTracking().Where(row => row.AccountId == doc.First || row.AccountId == doc.Second)
            .Select(row => new Signer(row.AccountId, row.DisplayName)).ToListAsync(ct);
        var terms = signatures.FirstOrDefault()?.Terms ?? doc.Terms;
        return View(new Page(kind, id, doc.Heading, terms, doc.BackLink, parties, signatures,
            doc.CanSign && terms == doc.Terms && signatures.All(row => row.SignerId != actor.AccountId), VersionOf(terms),
            doc.BeforePayment, doc.SigningClosed, doc.WithAgency, doc.BeforePayment && doc.First == actor.AccountId &&
                signatures.Any(row => row.SignerId == doc.First) && signatures.Any(row => row.SignerId == doc.Second),
            terms == doc.Terms ? doc.TermsArabic : null, facts));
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
        var (result, doc) = await SignOne(kind, id, actor, strokes, termsVersion, ct);
        if (result == Signing.Missing) return NotFound();
        if (result == Signing.Already) return RedirectToAction(nameof(Index), new { kind, id });
        if (result == Signing.Changed)
        {
            TempData["HostingError"] = "Agreement terms changed. Review the change with the other party.";
            return RedirectToAction(nameof(Index), new { kind, id });
        }
        if (result == Signing.Completed && doc!.BeforePayment)
            BookingSignatures.Notify(db, doc.First, id, "ready",
                "Both signatures are saved. You can now pay for your booking.", $"/checkout/bookings/{id}");
        // The agency waits for the supplier, and the supplier for the host, before travelers can book: they hear about the last signature at once.
        if (result == Signing.Completed && kind is ("activity" or "hosting") && actor.AccountId == doc!.Second)
            Tell(doc.First, $"{kind}:{id}:Signed", "Both sides signed the agreement.", kind == "activity" ? $"/agency/activity/{id}" : $"/hosting/{id}");
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
        TempData["HostingNotice"] = "Your signature is saved.";
        // After signing, the person returns to the page of the request, where the next step is written.
        return kind switch
        {
            "activity" => LocalRedirect($"/agency/activity/{id}"),
            "hosting" => LocalRedirect($"/hosting/{id}"),
            _ => RedirectToAction(nameof(Index), new { kind, id })
        };
    }

    private enum Signing { Missing, Already, Changed, Saved, Completed }

    /// <summary>Adds this person's signature to one agreement. The caller owns the transaction and saves.</summary>
    private async Task<(Signing Result, AgreementTerms.Document? Doc)> SignOne(string kind, Guid id, Account actor, List<List<Point>> strokes, string? version, CancellationToken ct)
    {
        var key = $"roamly-signature:{kind}:{id}";
        await db.Database.ExecuteSqlInterpolatedAsync($"""
            DECLARE @result int;
            EXEC @result = sp_getapplock @Resource = {key}, @LockMode = 'Exclusive', @LockOwner = 'Transaction', @LockTimeout = 5000;
            IF @result < 0 THROW 51072, 'Agreement is busy.', 1;
            """, ct);
        var doc = await agreements.Find(kind, id, actor.AccountId, ct);
        if (doc is null || !doc.CanSign) return (Signing.Missing, null);
        var signatures = await db.AgreementSignatures.AsNoTracking().Where(row => row.AgreementKind == kind && row.AgreementId == id).ToListAsync(ct);
        if (signatures.Any(row => row.SignerId == actor.AccountId)) return (Signing.Already, doc);
        if (version != VersionOf(doc.Terms) || signatures.Any(row => row.Terms != doc.Terms)) return (Signing.Changed, doc);
        db.AgreementSignatures.Add(new AgreementSignature
        {
            AgreementKind = kind, AgreementId = id, SignerId = actor.AccountId, SignerName = actor.DisplayName,
            Terms = doc.Terms, InkJson = JsonSerializer.Serialize(strokes, JsonSerializerOptions.Web), SignedUtc = DateTime.UtcNow
        });
        return (signatures.Count == 1 ? Signing.Completed : Signing.Saved, doc);
    }

    private void Tell(Guid account, string eventKey, string title, string link) => db.Notifications.Add(new Notification
    {
        Id = Guid.NewGuid(), AccountId = account, EventKey = eventKey, Channel = "InApp", Status = "Pending", CreatedUtc = DateTime.UtcNow,
        PayloadJson = JsonSerializer.Serialize(new { title, link })
    });

    /// <summary>Every activity and hosting agreement this partner still has to sign, on one page with one signature.</summary>
    [Authorize(Roles = "Supplier,Agency,Host")]
    [HttpGet("waiting")]
    public async Task<IActionResult> Waiting(CancellationToken ct)
    {
        var actor = await Actor(ct);
        if (actor is null) return Forbid();
        var me = actor.AccountId;
        var now = DateTime.UtcNow;
        var jordanNow = TimeZoneInfo.ConvertTimeFromUtc(now, Roamly.Web.Services.Hosting.HostingService.JordanTime);
        var activities = await db.CoordinationRequests.AsNoTracking().Where(row => (row.AgencyId == me || row.SupplierId == me) && row.Status == "Confirmed" &&
                row.ActivityLocalTime > jordanNow && !db.AgreementSignatures.Any(sign => sign.AgreementKind == "activity" && sign.AgreementId == row.RequestId && sign.SignerId == me))
            .OrderBy(row => row.AgencyPackage.StartDate).ThenBy(row => row.PackageId).ThenBy(row => row.ActivityLocalTime)
            .Select(row => new { row.RequestId, row.PackageId, Package = row.AgencyPackage.Title, PackageArabic = row.AgencyPackage.TitleArabic, row.Activity, row.ActivityArabic,
                Other = row.AgencyId == me ? row.Supplier.BusinessName : row.Agency.BusinessName,
                OtherSigned = db.AgreementSignatures.Any(sign => sign.AgreementKind == "activity" && sign.AgreementId == row.RequestId) }).ToListAsync(ct);
        var hosting = await db.HostingRequests.AsNoTracking().Where(row => (row.HostId == me || row.SupplierId == me) && row.Status == "Accepted" && row.StartsUtc > now &&
                !db.AgreementSignatures.Any(sign => sign.AgreementKind == "hosting" && sign.AgreementId == row.Id && sign.SignerId == me)).OrderBy(row => row.StartsUtc)
            .Select(row => new { row.Id, row.Dish, Other = db.Accounts.Where(account => account.AccountId == (row.HostId == me ? row.SupplierId : row.HostId)).Select(account => account.DisplayName).FirstOrDefault(),
                OtherSigned = db.AgreementSignatures.Any(sign => sign.AgreementKind == "hosting" && sign.AgreementId == row.Id) }).ToListAsync(ct);
        var list = new List<WaitingAgreement>();
        foreach (var row in activities)
            if (await agreements.Find("activity", row.RequestId, me, ct) is { CanSign: true } doc)
                list.Add(new("activity", row.RequestId, row.Activity, row.ActivityArabic, row.Other, row.OtherSigned, doc.Terms, doc.TermsArabic ?? doc.Terms, VersionOf(doc.Terms), row.PackageId, row.Package, row.PackageArabic));
        foreach (var row in hosting)
            if (await agreements.Find("hosting", row.Id, me, ct) is { CanSign: true } doc)
                list.Add(new("hosting", row.Id, row.Dish, Roamly.Web.Services.Hosting.HostDetails.Find(row.Dish)?.Arabic, row.Other ?? "", row.OtherSigned, doc.Terms, doc.TermsArabic ?? doc.Terms, VersionOf(doc.Terms), Guid.Empty, null, null));
        return View(list);
    }

    [Authorize(Roles = "Supplier,Agency,Host")]
    [HttpPost("waiting")]
    [RequestSizeLimit(150000)]
    public async Task<IActionResult> SignMany(string? ink, string? acknowledged, string[]? items, CancellationToken ct)
    {
        var actor = await Actor(ct);
        if (actor is null) return Forbid();
        var strokes = Parse(ink);
        var chosen = (items ?? []).Distinct().Take(200).Select(item => item.Split('|')).Where(part => part.Length == 3 && part[0] is ("activity" or "hosting") && Guid.TryParse(part[1], out _))
            .Select(part => (Kind: part[0], Id: Guid.Parse(part[1]), Version: part[2])).OrderBy(row => row.Kind).ThenBy(row => row.Id).ToList();
        if (acknowledged != "yes" || strokes is null || chosen.Count == 0)
        {
            TempData["HostingError"] = "Choose the agreements, draw your signature and confirm you reviewed them.";
            return RedirectToAction(nameof(Waiting));
        }
        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        var changed = false;
        var completed = new HashSet<(string Kind, Guid First)>();
        foreach (var (kind, id, version) in chosen)
        {
            var (result, doc) = await SignOne(kind, id, actor, strokes, version, ct);
            changed |= result is Signing.Changed or Signing.Missing;
            if (result == Signing.Completed && actor.AccountId == doc!.Second) completed.Add((kind, doc.First));
        }
        // One message to each partner, however many agreements were signed.
        foreach (var (kind, first) in completed)
            Tell(first, $"{kind}:{Guid.NewGuid()}:SignedTogether", "Your partner signed the agreements waiting for you both.", kind == "activity" ? "/agency/packages" : "/hosting");
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
        TempData[changed ? "HostingError" : "HostingNotice"] = changed ? "Some agreements changed and were not signed. Read them again." : "Your signature is saved.";
        return RedirectToAction(nameof(Waiting));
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
