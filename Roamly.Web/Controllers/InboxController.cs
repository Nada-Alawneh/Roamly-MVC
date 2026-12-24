using System.Data;
using System.Security.Claims;
using System.Text.Json;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Roamly.Web.Data;
using Roamly.Web.Data.Entities;
using Roamly.Web.Services.Catalog;
using Roamly.Web.Services.Hosting;

namespace Roamly.Web.Controllers;

[Authorize(AuthenticationSchemes = "Identity.Application,Roamly.Applicant")]
[AutoValidateAntiforgeryToken]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
[Route("inbox")]
public sealed class InboxController(RoamlyDbContext db, UserManager<RoamlyIdentityUser> users,
    SupplierCatalogService catalog) : Controller
{
    public sealed record Entry(Guid Id, string Kind, string Other, string? Role, DateTime Updated, int Unread, string? Preview, string? Photo = null);
    public sealed record InboxPage(List<Entry> Threads, Guid? ApplicationId, bool Admin, int NoticeCount, string? RoleFilter, bool UnreadOnly,
        IReadOnlyList<string> PartnerRoles);
    public sealed record Line(long Id, string Name, bool Mine, string Body, DateTime SentUtc);
    public sealed record ThreadPage(Guid Id, string Kind, List<Line> Messages, string? Related, string Name, string? OtherRole, string? Photo);
    public sealed record NoticeItem(Guid Id, string Title, string? Link, DateTime CreatedUtc, bool Read);
    private sealed record Actor(Guid Id, string Role, bool Applicant);
    public sealed record NoticeContent(string Title, string? Link);

    [HttpGet("")]
    public async Task<IActionResult> Index(string? role, bool unreadOnly, CancellationToken ct)
    {
        var actor = await Current(ct);
        if (actor is null) return Forbid();
        var partnerRoles = ConversationAccess.PartnerRoles(actor.Role, actor.Applicant);
        role = role is not null && partnerRoles.Contains(role) ? role : null;
        var rows = await Threads(actor).Where(row => role == null || row.Conversation.ConversationParticipants
            .Any(other => other.AccountId != actor.Id && other.Account.RoleCode == role)).Select(row => new
        {
            Id = row.ConversationId,
            Kind = row.Conversation.ConversationKind,
            Other = row.Conversation.ConversationParticipants.Where(other => other.AccountId != actor.Id)
                .Select(other => other.Account.DisplayName).FirstOrDefault() ?? "Roamly",
            Photo = row.Conversation.ConversationParticipants.Where(other => other.AccountId != actor.Id)
                .Select(other => other.Account.AvatarStorageKey).FirstOrDefault(),
            Role = row.Conversation.ConversationParticipants.Where(other => other.AccountId != actor.Id)
                .Select(other => other.Account.RoleCode).FirstOrDefault(),
            Preview = db.Messages.Where(message => message.ConversationId == row.ConversationId)
                .OrderByDescending(message => message.MessageId).Select(message => message.Body).FirstOrDefault(),
            Updated = db.Messages.Where(message => message.ConversationId == row.ConversationId)
                .Max(message => (DateTime?)message.SentUtc) ?? row.Conversation.StartedUtc,
            Unread = db.Messages.Count(message => message.ConversationId == row.ConversationId && message.SenderId != actor.Id &&
                (row.LastReadUtc == null || message.SentUtc > row.LastReadUtc))
        }).Where(row => !unreadOnly || row.Unread > 0).OrderByDescending(row => row.Updated).ToListAsync(ct);
        var entries = rows.Select(row => new Entry(row.Id, row.Kind, row.Other, row.Role, row.Updated, row.Unread, row.Preview, row.Photo)).ToList();
        var application = actor.Applicant ? await db.AccountReviews.Where(row => row.AccountId == actor.Id && row.Status == "Pending")
            .OrderByDescending(row => row.CreatedUtc).Select(row => (Guid?)row.Id).FirstOrDefaultAsync(ct) : null;
        var unread = await Notices(actor).CountAsync(row => row.ReadUtc == null, ct);
        return View(new InboxPage(entries, application, actor.Role == "Admin", unread, role, unreadOnly, partnerRoles));
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> Thread(Guid id, CancellationToken ct)
    {
        var actor = await Current(ct);
        if (actor is null) return Forbid();
        var conversation = await Threads(actor).Where(row => row.ConversationId == id)
            .Select(row => row.Conversation).SingleOrDefaultAsync(ct);
        if (conversation is null) return NotFound();
        // A hosting request has its chat beside its details, so there is only one place to read and answer.
        if (conversation is { ConversationKind: "HostRequest", HostingRequestId: Guid request }) return LocalRedirect($"/hosting/{request}#chat");
        var lines = await db.Messages.Where(row => row.ConversationId == id)
            .OrderByDescending(row => row.MessageId).Take(100)
            .Select(row => new Line(row.MessageId, row.ConversationParticipant.Account.DisplayName,
                row.SenderId == actor.Id, row.Body, row.SentUtc)).ToListAsync(ct);
        lines.Reverse();
        if (lines.LastOrDefault() is { } last)
            await ConversationAccess.MarkReadAsync(db, actor.Id, id, last.SentUtc, ct);

        var related = conversation.ConversationKind switch
        {
            "Coordination" => $"/agencyDashboard/package-studio/activity/{conversation.RequestId}",
            "HostRequest" => $"/hosting/{conversation.HostingRequestId}",
            "PackageInquiry" => $"/package-changes/{id}",
            "ServiceInquiry" => $"/jordan/reserve/service/{conversation.ServiceId}",
            "AccountReview" when actor.Role == "Admin" => "/adminDashboard/account-reviews",
            _ => null
        };
        var recipient = await db.ConversationParticipants.Where(row => row.ConversationId == id && row.AccountId != actor.Id)
            .Select(row => new { row.Account.DisplayName, row.Account.RoleCode, row.Account.AvatarStorageKey }).FirstOrDefaultAsync(ct);
        return View(new ThreadPage(id, conversation.ConversationKind, lines, related, recipient?.DisplayName ?? "Roamly", recipient?.RoleCode, recipient?.AvatarStorageKey));
    }

    [HttpPost("{id:guid}/messages")]
    public async Task<IActionResult> Send(Guid id, string? body, CancellationToken ct)
    {
        var actor = await Current(ct);
        if (actor is null) return Forbid();
        if (!await Threads(actor).AnyAsync(row => row.ConversationId == id, ct)) return NotFound();
        if (body?.Trim() is not { Length: > 0 and <= 2000 } text)
        {
            TempData["HostingError"] = "Enter a message of up to 2,000 characters.";
            return RedirectToAction(nameof(Thread), new { id });
        }
        db.Messages.Add(new Message { ConversationId = id, SenderId = actor.Id, Body = text });
        await db.SaveChangesAsync(ct);
        return RedirectToAction(nameof(Thread), new { id });
    }

    [HttpGet("service/{id:guid}")]
    public async Task<IActionResult> Service(Guid id, CancellationToken ct)
    {
        var actor = await Current(ct);
        if (actor?.Role != "Traveler") return Forbid();
        var service = (await catalog.PublicAsync(ct)).FirstOrDefault(row => row.Id == id);
        ViewData["OfferTitleArabic"] = service?.TitleArabic;
        return service is null ? NotFound() : View(new Entry(id, "ServiceInquiry", service.Title, "Supplier", DateTime.UtcNow, 0, null));
    }

    [HttpPost("service/{id:guid}")]
    public async Task<IActionResult> StartService(Guid id, string? body, CancellationToken ct)
    {
        var actor = await Current(ct);
        if (actor?.Role != "Traveler") return Forbid();
        if (body?.Trim() is not { Length: > 0 and <= 2000 } text)
        {
            TempData["HostingError"] = "Enter a message of up to 2,000 characters.";
            return RedirectToAction(nameof(Service), new { id });
        }

        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        if (!(await catalog.PublicAsync(ct)).Any(row => row.Id == id)) return NotFound();
        var supplier = await db.SupplierServices.Where(row => row.ServiceId == id).Select(row => row.SupplierId).SingleAsync(ct);
        var thread = await Threads(actor).Where(row => row.Conversation.ServiceId == id && row.Conversation.ConversationKind == "ServiceInquiry")
            .Select(row => (Guid?)row.ConversationId).FirstOrDefaultAsync(ct);
        if (thread is null)
        {
            var created = new Conversation { ConversationId = Guid.NewGuid(), ConversationKind = "ServiceInquiry", ServiceId = id,
                ConversationParticipants = [new() { AccountId = actor.Id }, new() { AccountId = supplier }] };
            db.Add(created);
            await db.SaveChangesAsync(ct);
            thread = created.ConversationId;
        }
        db.Messages.Add(new Message { ConversationId = thread.Value, SenderId = actor.Id, Body = text });
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
        return RedirectToAction(nameof(Thread), new { id = thread.Value });
    }

    [HttpPost("application/{id:guid}")]
    public async Task<IActionResult> Application(Guid id, CancellationToken ct)
    {
        var actor = await Current(ct);
        if (actor is null) return Forbid();
        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        var review = await db.AccountReviews.AsNoTracking().SingleOrDefaultAsync(row => row.Id == id, ct);
        if (review is null || (actor.Role != "Admin" && (!actor.Applicant || review.AccountId != actor.Id))) return NotFound();
        var existing = await db.Conversations.Where(row => row.AccountReviewId == id).Select(row => (Guid?)row.ConversationId).SingleOrDefaultAsync(ct);
        if (existing != null)
            return RedirectToAction(nameof(Thread), new { id = existing });

        Guid? admin = actor.Role == "Admin" ? actor.Id : await db.Accounts.AsNoTracking()
            .Where(row => row.RoleCode == "Admin" && !row.IsSuspended).OrderBy(row => row.CreatedUtc)
            .Select(row => (Guid?)row.AccountId).FirstOrDefaultAsync(ct);
        if (admin is null) return NotFound();
        var conversation = new Conversation { ConversationId = Guid.NewGuid(), ConversationKind = "AccountReview", AccountReviewId = id,
            ConversationParticipants = [new() { AccountId = admin.Value }, new() { AccountId = review.AccountId }] };
        db.Conversations.Add(conversation);
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
        return RedirectToAction(nameof(Thread), new { id = conversation.ConversationId });
    }

    [HttpPost("applicant-sign-out")]
    public async Task<IActionResult> ApplicantSignOut()
    {
        await HttpContext.SignOutAsync("Roamly.Applicant");
        return LocalRedirect("/travelerDashboard/sign-in.html");
    }

    [HttpGet("notifications")]
    public async Task<IActionResult> Notifications(CancellationToken ct)
    {
        var actor = await Current(ct);
        if (actor is null) return Forbid();
        var rows = await Notices(actor).OrderByDescending(row => row.CreatedUtc).Take(100).ToListAsync(ct);
        return View(rows.Select(row =>
        {
            var content = JsonSerializer.Deserialize<NoticeContent>(row.PayloadJson, JsonSerializerOptions.Web);
            var link = content?.Link;
            return new NoticeItem(row.Id, Title(row.EventKey, actor.Role) ?? content?.Title ?? "Roamly notification",
                link != null && Url.IsLocalUrl(link) ? link : null, row.CreatedUtc, row.ReadUtc != null);
        }).ToList());
    }

    [HttpPost("notifications/{id:guid}")]
    public async Task<IActionResult> Read(Guid id, CancellationToken ct)
    {
        var actor = await Current(ct);
        if (actor is null) return Forbid();
        var row = await Notices(actor).SingleOrDefaultAsync(row => row.Id == id, ct);
        if (row is null) return NotFound();
        var now = DateTime.UtcNow;
        await Notices(actor).Where(notice => notice.Id == id && notice.ReadUtc == null)
            .ExecuteUpdateAsync(set => set.SetProperty(notice => notice.ReadUtc, now), ct);
        var link = JsonSerializer.Deserialize<NoticeContent>(row.PayloadJson, JsonSerializerOptions.Web)?.Link;
        return link is not null && Url.IsLocalUrl(link) ? LocalRedirect(link) : RedirectToAction(nameof(Notifications));
    }

    // The database writes one general title for every change. The person reads what happened instead.
    private static string? Title(string eventKey, string role) => (eventKey.Split(':')[0], eventKey.Split(':')[^1], role) switch
    {
        ("hosting", "Pending", "Host") => "You have a new hosting request.",
        ("hosting", "Accepted", "Supplier") => "The host accepted your request.",
        ("hosting", "Rejected", "Supplier") => "The host declined your request.",
        ("booking", "PendingPayment", "Traveler") => "Your booking is saved. Sign the agreement next.",
        ("booking", "PendingPayment", _) => "You have a new booking request.",
        ("booking", "Confirmed", _) => "A booking is confirmed.",
        ("booking", "Cancelled", _) => "A booking was cancelled.",
        _ => null
    };

    private IQueryable<Notification> Notices(Actor actor) => db.Notifications.AsNoTracking().Where(row =>
        row.AccountId == actor.Id && row.Channel == "InApp" &&
        (!actor.Applicant || row.EventKey.StartsWith("message:") || row.EventKey.StartsWith("review:")));

    private IQueryable<ConversationParticipant> Threads(Actor actor) =>
        ConversationAccess.For(db, actor.Id, actor.Role, actor.Applicant).AsNoTracking();

    private async Task<Actor?> Current(CancellationToken ct)
    {
        var principal = (await HttpContext.AuthenticateAsync(IdentityConstants.ApplicationScheme)).Principal;
        var applicant = principal is null;
        principal ??= (await HttpContext.AuthenticateAsync("Roamly.Applicant")).Principal;
        if (principal is null || await users.GetUserAsync(principal) is not { } user) return null;
        var account = await db.Accounts.AsNoTracking().SingleOrDefaultAsync(row => row.AccountId == user.AccountId && !row.IsSuspended, ct);
        if (account is null) return null;
        if (!applicant) return principal.IsInRole(account.RoleCode) ? new Actor(account.AccountId, account.RoleCode, false) : null;
        if (principal.FindFirstValue("security-stamp") != await users.GetSecurityStampAsync(user)) return null;
        return await db.AccountReviews.Where(row => row.AccountId == account.AccountId).OrderByDescending(row => row.CreatedUtc)
            .Select(row => row.Status).FirstOrDefaultAsync(ct) == "Pending" ? new Actor(account.AccountId, account.RoleCode, true) : null;
    }
}
