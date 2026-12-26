using System.Data;
using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Roamly.Web.Data;
using Roamly.Web.Data.Entities;
using Roamly.Web.Services.Catalog;
using Roamly.Web.Services.Hosting;
using Roamly.Web.Services.Navigation;
using Roamly.Web.Services.Notifications;

namespace Roamly.Web.Controllers;

[Authorize(AuthenticationSchemes = "Identity.Application,Roamly.Applicant")]
[AutoValidateAntiforgeryToken]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
[Route("inbox")]
public sealed class InboxController(RoamlyDbContext db, UserManager<RoamlyIdentityUser> users,
    SupplierCatalogService catalog, ChatOffers offers) : Controller
{
    /// <summary>One subject talked about with a person: a service, a package, an activity, a hosting request or an application.</summary>
    public sealed record Topic(Guid Id, string Kind, string? Title, string? TitleArabic, DateTime Updated, int Unread, string? Preview, bool PreviewMine);
    public sealed record Person(Guid Id, string Name, string? Role, string? Photo, List<Topic> Topics)
    {
        public Topic Latest => Topics[0];
        public int Unread => Topics.Sum(topic => topic.Unread);
    }
    public sealed record Line(long Id, bool Mine, string Body, DateTime SentUtc);
    /// <param name="Id">Null before the first message of a new chat.</param>
    public sealed record Chat(Guid? Id, Guid Person, string Name, string? Role, string? Photo, List<Topic> Topics, List<Line> Messages,
        string SendTo, string? Related, string? RelatedLabel, DateTime? SeenUtc);
    public sealed record Messenger(List<Person> People, Chat? Open, Guid? ApplicationId, string? RoleFilter, bool UnreadOnly,
        IReadOnlyList<string> PartnerRoles, bool HasChats, string? From);
    private sealed record Actor(Guid Id, string Role, bool Applicant);

    [HttpGet("")]
    public async Task<IActionResult> Index(string? role, bool unreadOnly, string? from, CancellationToken ct)
    {
        var actor = await Current(ct);
        return actor is null ? Forbid() : await Show(actor, null, role, unreadOnly, from, ct);
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> Thread(Guid id, string? role, string? from, CancellationToken ct)
    {
        var actor = await Current(ct);
        if (actor is null) return Forbid();
        var row = await Threads(actor).Where(row => row.ConversationId == id).Select(row => new
        {
            row.Conversation, row.HiddenUtc,
            Other = row.Conversation.ConversationParticipants.Where(other => other.AccountId != actor.Id)
                .Select(other => new { other.AccountId, other.Account.DisplayName, other.Account.RoleCode, other.Account.AvatarStorageKey, other.LastReadUtc }).First()
        }).SingleOrDefaultAsync(ct);
        if (row is null) return NotFound();
        var lines = await db.Messages.Where(message => message.ConversationId == id && (row.HiddenUtc == null || message.SentUtc > row.HiddenUtc))
            .OrderByDescending(message => message.MessageId).Take(200)
            .Select(message => new Line(message.MessageId, message.SenderId == actor.Id, message.Body, message.SentUtc)).ToListAsync(ct);
        lines.Reverse();
        if (lines.LastOrDefault() is { } last)
            await ConversationAccess.MarkReadAsync(db, actor.Id, id, last.SentUtc, ct);

        var conversation = row.Conversation;
        (string? related, string? label) = conversation.ConversationKind switch
        {
            "Coordination" => ($"/agency/activity/{conversation.RequestId}", "Open the request"),
            "HostRequest" => ($"/hosting/{conversation.HostingRequestId}", "Open the request"),
            // Offers show between the messages; the provider's button opens the form for a new one.
            "PackageInquiry" when actor.Role == "Agency" => ($"/package-changes/{id}#new-offer", "Send an offer"),
            "PackageInquiry" => ($"/jordan/offers?kind=packages&package={conversation.PackageId}", "Open the package"),
            "ServiceInquiry" when actor.Role == "Supplier" => ($"/offers/new/{id}", "Send an offer"),
            "ServiceInquiry" when actor.Role == "Traveler" => ($"/jordan/reserve/service/{conversation.ServiceId}", "Open the service"),
            "AccountReview" when actor.Role == "Admin" => ($"/admin/account-reviews/{await db.AccountReviews.Where(review => review.Id == conversation.AccountReviewId).Select(review => review.AccountId).SingleAsync(ct)}", "Open the application"),
            _ => ((string?)null, (string?)null)
        };
        var other = row.Other;
        ViewData["Offers"] = (await offers.ForAsync(id, ct)).Where(offer => row.HiddenUtc == null || offer.CreatedUtc > row.HiddenUtc).ToList();
        return await Show(actor, new Chat(id, other.AccountId, other.DisplayName, other.RoleCode, other.AvatarStorageKey, [], lines,
            $"/inbox/{id}/messages", related, label, other.LastReadUtc), role, false, from, ct);
    }

    /// <summary>The list of people and, beside it, the open chat.</summary>
    private async Task<IActionResult> Show(Actor actor, Chat? open, string? role, bool unreadOnly, string? from, CancellationToken ct)
    {
        var partnerRoles = ConversationAccess.PartnerRoles(actor.Role, actor.Applicant);
        role = role is not null && partnerRoles.Contains(role) ? role : null;
        var rows = await Threads(actor).Select(row => new
        {
            row.ConversationId, row.HiddenUtc, Kind = row.Conversation.ConversationKind, row.Conversation.StartedUtc,
            Title = row.Conversation.Service != null ? row.Conversation.Service.Title : row.Conversation.Package != null ? row.Conversation.Package.Title
                : row.Conversation.Request != null ? row.Conversation.Request.Activity
                : db.HostingRequests.Where(request => request.Id == row.Conversation.HostingRequestId).Select(request => request.Dish).FirstOrDefault(),
            TitleArabic = row.Conversation.Service != null ? row.Conversation.Service.TitleArabic : row.Conversation.Package != null ? row.Conversation.Package.TitleArabic
                : row.Conversation.Request != null ? row.Conversation.Request.ActivityArabic : null,
            Other = row.Conversation.ConversationParticipants.Where(other => other.AccountId != actor.Id)
                .Select(other => new { other.AccountId, other.Account.DisplayName, other.Account.RoleCode, other.Account.AvatarStorageKey }).First(),
            Last = db.Messages.Where(message => message.ConversationId == row.ConversationId && (row.HiddenUtc == null || message.SentUtc > row.HiddenUtc))
                .OrderByDescending(message => message.MessageId).Select(message => new { message.Body, message.SentUtc, message.SenderId }).FirstOrDefault(),
            Unread = db.Messages.Count(message => message.ConversationId == row.ConversationId && message.SenderId != actor.Id &&
                (row.LastReadUtc == null || message.SentUtc > row.LastReadUtc) && (row.HiddenUtc == null || message.SentUtc > row.HiddenUtc))
        }).ToListAsync(ct);
        // Like any messenger: one row for each person, the newest first. A chat without a message, or a deleted one, is not listed.
        var people = rows.Where(row => row.Last is not null).GroupBy(row => row.Other.AccountId).Select(group =>
        {
            var other = group.First().Other;
            return new Person(other.AccountId, other.DisplayName, other.RoleCode, other.AvatarStorageKey, group.OrderByDescending(row => row.Last!.SentUtc)
                .Select(row => new Topic(row.ConversationId, row.Kind, row.Title, row.TitleArabic ?? (row.Kind == "HostRequest" && row.Title is not null ? HostDetails.Find(row.Title)?.Arabic : null),
                    row.Last!.SentUtc, row.Unread, row.Last.Body, row.Last.SenderId == actor.Id)).ToList());
        }).OrderByDescending(person => person.Latest.Updated).ToList();
        if (open is not null)
        {
            var topics = people.FirstOrDefault(person => person.Id == open.Person)?.Topics.ToList() ?? [];
            if (open.Id is Guid current && topics.All(topic => topic.Id != current) && rows.FirstOrDefault(row => row.ConversationId == current) is { } empty)
                topics.Insert(0, new Topic(current, empty.Kind, empty.Title, empty.TitleArabic, empty.StartedUtc, 0, null, false));
            open = open with { Topics = topics };
        }
        // Everyone this account may talk to, even before the first chat. Roamly's team is listed only once it has written about an application.
        var known = partnerRoles.Where(code => code != "Admin" || people.Any(person => person.Role == code)).ToList();
        var hasChats = people.Count > 0;
        people = people.Where(person => (role is null || person.Role == role) && (!unreadOnly || person.Unread > 0)).ToList();
        var application = actor.Applicant ? await db.AccountReviews.Where(row => row.AccountId == actor.Id && row.Status == "Pending")
            .OrderByDescending(row => row.CreatedUtc).Select(row => (Guid?)row.Id).FirstOrDefaultAsync(ct) : null;
        ViewData["Asked"] = await AskedOf(actor.Id, actor.Applicant, ct);

        // The back button returns to the page the person came from, and moving between chats does not lose it.
        from ??= Uri.TryCreate(Request.Headers.Referer, UriKind.Absolute, out var origin) && origin.Authority == Request.Host.Value ? origin.PathAndQuery : null;
        if (from is null || !Url.IsLocalUrl(from) || from.StartsWith("/inbox", StringComparison.OrdinalIgnoreCase) || from.StartsWith("/sign-in", StringComparison.OrdinalIgnoreCase) || from == "/") from = null;
        if (from is not null) ViewData.SetBack(from, "Back to where you were");
        return View("Index", new Messenger(people, open, application, role, unreadOnly, known, hasChats, from));
    }

    // What the admin asked an applicant to clarify, shown where the applicant answers.
    private async Task<string?> AskedOf(Guid account, bool applicant, CancellationToken ct) => !applicant ? null :
        await db.AccountReviews.Where(row => row.AccountId == account && row.Status == "Pending").OrderByDescending(row => row.CreatedUtc)
            .Select(row => row.Reason).FirstOrDefaultAsync(ct);

    [HttpPost("{id:guid}/messages")]
    public async Task<IActionResult> Send(Guid id, string? body, string? role, string? from, CancellationToken ct)
    {
        var actor = await Current(ct);
        if (actor is null) return Forbid();
        if (!await Threads(actor).AnyAsync(row => row.ConversationId == id, ct)) return NotFound();
        if (body?.Trim() is not { Length: > 0 and <= 2000 } text)
        {
            TempData["HostingError"] = "Enter a message of up to 2,000 characters.";
            return RedirectToAction(nameof(Thread), new { id, role, from });
        }
        await ConversationAccess.SendAsync(db, id, actor.Id, text, ct);
        return RedirectToAction(nameof(Thread), new { id, role, from });
    }

    /// <summary>Deletes the chat with this person from the reader's own list. The other person keeps theirs.</summary>
    [HttpPost("{id:guid}/delete")]
    public async Task<IActionResult> Delete(Guid id, string? from, CancellationToken ct)
    {
        var actor = await Current(ct);
        if (actor is null) return Forbid();
        var other = await Threads(actor).Where(row => row.ConversationId == id)
            .Select(row => row.Conversation.ConversationParticipants.Where(peer => peer.AccountId != actor.Id).Select(peer => (Guid?)peer.AccountId).FirstOrDefault())
            .SingleOrDefaultAsync(ct);
        if (other is null) return NotFound();
        var chats = await Threads(actor).Where(row => row.Conversation.ConversationParticipants.Any(peer => peer.AccountId == other))
            .Select(row => row.ConversationId).ToListAsync(ct);
        var now = DateTime.UtcNow;
        await db.ConversationParticipants.Where(row => row.AccountId == actor.Id && chats.Contains(row.ConversationId))
            .ExecuteUpdateAsync(set => set.SetProperty(row => row.HiddenUtc, now).SetProperty(row => row.LastReadUtc, now), ct);
        foreach (var chat in chats) await ConversationAccess.MarkReadAsync(db, actor.Id, chat, now, ct);
        TempData["HostingNotice"] = "The chat was deleted from your messages.";
        return RedirectToAction(nameof(Index), new { from });
    }

    [HttpGet("service/{id:guid}")]
    public async Task<IActionResult> Service(Guid id, string? from, CancellationToken ct)
    {
        var actor = await Current(ct);
        if (actor?.Role != "Traveler") return Forbid();
        if ((await catalog.PublicAsync(ct)).FirstOrDefault(row => row.Id == id) is not { } service) return NotFound();
        from ??= "/jordan/offers?kind=services";
        // An earlier chat about the same service opens again, so a question is never split over two chats.
        if (await Threads(actor).Where(row => row.Conversation.ServiceId == id && row.Conversation.ConversationKind == "ServiceInquiry")
                .Select(row => (Guid?)row.ConversationId).FirstOrDefaultAsync(ct) is Guid existing)
            return RedirectToAction(nameof(Thread), new { id = existing, from });
        var supplier = await db.SupplierServices.Where(row => row.ServiceId == id)
            .Join(db.Accounts, row => row.SupplierId, account => account.AccountId, (row, account) => new { account.AccountId, account.DisplayName, account.AvatarStorageKey }).SingleAsync(ct);
        ViewData["NewTopic"] = (service.Title, service.TitleArabic);
        return await Show(actor, new Chat(null, supplier.AccountId, supplier.DisplayName, "Supplier", supplier.AvatarStorageKey, [], [],
            $"/inbox/service/{id}", $"/jordan/reserve/service/{id}", "Open the service", null), null, false, from, ct);
    }

    [HttpPost("service/{id:guid}")]
    public async Task<IActionResult> StartService(Guid id, string? body, string? from, CancellationToken ct)
    {
        var actor = await Current(ct);
        if (actor?.Role != "Traveler") return Forbid();
        if (body?.Trim() is not { Length: > 0 and <= 2000 } text)
        {
            TempData["HostingError"] = "Enter a message of up to 2,000 characters.";
            return RedirectToAction(nameof(Service), new { id, from });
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
        await ConversationAccess.SendAsync(db, thread.Value, actor.Id, text, ct);
        await transaction.CommitAsync(ct);
        return RedirectToAction(nameof(Thread), new { id = thread.Value, from });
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
        return LocalRedirect("/sign-in");
    }

    [HttpGet("notifications")]
    public async Task<IActionResult> Notifications(CancellationToken ct)
    {
        var actor = await Current(ct);
        if (actor is null) return Forbid();
        var rows = await NoticeFeed.For(db, actor.Id, actor.Applicant).OrderByDescending(row => row.CreatedUtc).Take(100).ToListAsync(ct);
        return View(await NoticeFeed.ShowAll(db, rows, actor.Role, ct));
    }

    [HttpPost("notifications/read-all")]
    public async Task<IActionResult> ReadAll(CancellationToken ct)
    {
        var actor = await Current(ct);
        if (actor is null) return Forbid();
        var now = DateTime.UtcNow;
        await db.Notifications.Where(row => row.AccountId == actor.Id && row.Channel == "InApp" && row.ReadUtc == null)
            .ExecuteUpdateAsync(set => set.SetProperty(row => row.ReadUtc, now), ct);
        return RedirectToAction(nameof(Notifications));
    }

    [HttpPost("notifications/{id:guid}")]
    public async Task<IActionResult> Read(Guid id, CancellationToken ct)
    {
        var actor = await Current(ct);
        if (actor is null) return Forbid();
        var row = await NoticeFeed.For(db, actor.Id, actor.Applicant).SingleOrDefaultAsync(row => row.Id == id, ct);
        if (row is null) return NotFound();
        var now = DateTime.UtcNow;
        await NoticeFeed.For(db, actor.Id, actor.Applicant).Where(notice => notice.Id == id && notice.ReadUtc == null)
            .ExecuteUpdateAsync(set => set.SetProperty(notice => notice.ReadUtc, now), ct);
        var link = NoticeFeed.Show(row, actor.Role).Link;
        return link is not null && Url.IsLocalUrl(link) ? LocalRedirect(link) : RedirectToAction(nameof(Notifications));
    }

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
