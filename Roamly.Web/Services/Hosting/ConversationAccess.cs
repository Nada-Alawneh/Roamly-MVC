using Microsoft.EntityFrameworkCore;
using Roamly.Web.Data;
using Roamly.Web.Data.Entities;

namespace Roamly.Web.Services.Hosting;

public static class ConversationAccess
{
    private sealed record Route(string Kind, string First, string Second, bool Application = false);

    private static readonly Route[] Routes =
    [
        new("ServiceInquiry", "Traveler", "Supplier"),
        new("PackageInquiry", "Traveler", "Agency"),
        new("Coordination", "Agency", "Supplier"),
        new("HostRequest", "Supplier", "Host"),
        new("AccountReview", "Admin", "Supplier", true),
        new("AccountReview", "Admin", "Agency", true),
        new("AccountReview", "Admin", "Host", true)
    ];

    public static string[] PartnerRoles(string role, bool applicant = false) =>
        Paths(role, applicant).Select(path => path.Peer).Distinct().ToArray();

    public static IQueryable<ConversationParticipant> For(RoamlyDbContext db, Guid account, string role, bool applicant = false)
    {
        var owned = db.ConversationParticipants.Where(row => row.AccountId == account &&
            row.Conversation.ConversationParticipants.Count() == 2);
        IQueryable<ConversationParticipant>? allowed = null;
        foreach (var (kind, peer) in Paths(role, applicant))
        {
            var matching = owned.Where(row => row.Conversation.ConversationKind == kind &&
                row.Conversation.ConversationParticipants.Any(other => other.AccountId != account &&
                    other.Account.RoleCode == peer && !other.Account.IsSuspended));
            allowed = allowed is null ? matching : allowed.Concat(matching);
        }
        return allowed ?? owned.Where(_ => false);
    }

    private static IEnumerable<(string Kind, string Peer)> Paths(string role, bool applicant) =>
        Routes.Where(route => (!applicant || route.Application) && (route.First == role || route.Second == role))
            .Select(route => (route.Kind, route.First == role ? route.Second : route.First));

    public static async Task MarkReadAsync(RoamlyDbContext db, Guid account, Guid conversation, DateTime through, CancellationToken ct)
    {
        await db.ConversationParticipants.Where(row => row.AccountId == account && row.ConversationId == conversation &&
                (row.LastReadUtc == null || row.LastReadUtc < through))
            .ExecuteUpdateAsync(set => set.SetProperty(row => row.LastReadUtc, through), ct);
        var link = $"/inbox/{conversation}";
        var seenAt = DateTime.UtcNow;
        await db.Database.ExecuteSqlInterpolatedAsync($"""
            UPDATE roamly.Notifications SET ReadUtc = {seenAt}
            WHERE AccountId = {account} AND Channel = 'InApp' AND ReadUtc IS NULL AND CreatedUtc <= {through}
              AND EventKey LIKE 'message:%' AND JSON_VALUE(PayloadJson, '$.link') = {link}
            """, ct);
    }

    /// <summary>
    /// Saves a message. "Delete chat" keeps the moment of deletion in HiddenUtc: older messages stay hidden for that person only, and a
    /// new message brings the chat back. The database announces a message only to people who never deleted the chat, so the rest are told here.
    /// </summary>
    public static async Task SendAsync(RoamlyDbContext db, Guid conversation, Guid sender, string body, CancellationToken ct)
    {
        var message = new Message { ConversationId = conversation, SenderId = sender, Body = body };
        db.Messages.Add(message);
        await db.SaveChangesAsync(ct);
        var link = $"/inbox/{conversation}";
        await db.Database.ExecuteSqlInterpolatedAsync($"""
            INSERT roamly.Notifications (Id, AccountId, EventKey, Channel, PayloadJson, Status, CreatedUtc)
            SELECT NEWID(), member.AccountId, CONCAT('message:', {message.MessageId}), 'InApp',
                (SELECT 'New message' AS title, {link} AS link FOR JSON PATH, WITHOUT_ARRAY_WRAPPER), 'Pending', SYSUTCDATETIME()
            FROM roamly.ConversationParticipants member JOIN roamly.Accounts account ON account.AccountId = member.AccountId
            WHERE member.ConversationId = {conversation} AND member.AccountId <> {sender} AND member.HiddenUtc IS NOT NULL AND account.IsSuspended = 0
            """, ct);
    }

    public sealed record ChatLine(string Sender, string Body, bool IsMine, DateTime SentUtc);

    public static async Task<List<ChatLine>> ReadAsync(RoamlyDbContext db, Guid account, Guid conversation, CancellationToken ct)
    {
        var messages = await db.Messages.AsNoTracking().Where(row => row.ConversationId == conversation &&
                !db.ConversationParticipants.Any(member => member.ConversationId == conversation && member.AccountId == account && member.HiddenUtc >= row.SentUtc))
            .OrderByDescending(row => row.MessageId).Take(100)
            .Select(row => new ChatLine(row.ConversationParticipant.Account.DisplayName, row.Body,
                row.SenderId == account, row.SentUtc)).ToListAsync(ct);
        if (messages.FirstOrDefault() is { } newest)
            await MarkReadAsync(db, account, conversation, newest.SentUtc, ct);
        messages.Reverse();
        return messages;
    }
}
