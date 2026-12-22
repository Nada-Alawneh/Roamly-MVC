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
        var owned = db.ConversationParticipants.Where(row => row.AccountId == account && row.HiddenUtc == null &&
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

    public sealed record ChatLine(string Sender, string Body, bool IsMine, DateTime SentUtc);

    public static async Task<List<ChatLine>> ReadAsync(RoamlyDbContext db, Guid account, Guid conversation, CancellationToken ct)
    {
        var messages = await db.Messages.AsNoTracking().Where(row => row.ConversationId == conversation)
            .OrderByDescending(row => row.MessageId).Take(100)
            .Select(row => new ChatLine(row.ConversationParticipant.Account.DisplayName, row.Body,
                row.SenderId == account, row.SentUtc)).ToListAsync(ct);
        if (messages.FirstOrDefault() is { } newest)
            await MarkReadAsync(db, account, conversation, newest.SentUtc, ct);
        messages.Reverse();
        return messages;
    }
}
