using Microsoft.EntityFrameworkCore;
using Roamly.Web.Data;
using Roamly.Web.Data.Entities;

namespace Roamly.Web.Services.Hosting;

public sealed class HostingService(RoamlyDbContext db)
{
    public static TimeZoneInfo JordanTime { get; } = TimeZoneInfo.FindSystemTimeZoneById("Asia/Amman");

    public sealed record HostOption(Guid Id, string Name, int? PlaceId, string? Area, string? ArabicArea, string? Dishes, string? Availability);
    public sealed record PlaceOption(int Id, string EnglishName, string ArabicName);
    public sealed record RequestCard(Guid Id, string Dish, string Supplier, string Host, DateTime StartsUtc,
        short PartySize, long FeeMinor, string Currency, byte MinorUnitDigits, string Status, string? Notes,
        string? DecisionReason, string? PrivateMeetingDetails, Guid? ServiceId, byte[] Version);

    public async Task<List<HostOption>> AvailableHostsAsync(CancellationToken ct) =>
        await (from account in ApprovedHosts()
               join profile in db.LocalHostProfiles.AsNoTracking() on account.AccountId equals profile.Id into profiles
               from profile in profiles.DefaultIfEmpty()
               join place in db.Places.AsNoTracking() on profile.PlaceId equals place.PlaceId into places
               from place in places.DefaultIfEmpty()
               orderby account.DisplayName
            select new HostOption(account.AccountId, account.DisplayName, profile == null ? null : profile.PlaceId,
                place == null ? null : place.EnglishName, place == null ? null : place.ArabicName,
                profile == null ? null : profile.TraditionalDishes, profile == null ? null : profile.ProfileNotes))
            .ToListAsync(ct);

    private IQueryable<Account> ApprovedHosts() => db.Accounts.AsNoTracking().Where(account =>
        account.RoleCode == "Host" && !account.IsSuspended &&
        !db.LocalHostProfiles.Any(profile => profile.Id == account.AccountId && !profile.AcceptingRequests) &&
        db.AccountReviews.Where(review => review.AccountId == account.AccountId)
            .OrderByDescending(review => review.CreatedUtc).Select(review => review.Status).FirstOrDefault() == "Approved");

    private IQueryable<RequestCard> Cards(Guid actorId, Guid? requestId = null) =>
        from request in db.HostingRequests.AsNoTracking()
        join supplier in db.Accounts on request.SupplierId equals supplier.AccountId
        join host in db.Accounts on request.HostId equals host.AccountId
        join currency in db.Currencies on request.CurrencyCode equals currency.Code
        where (request.SupplierId == actorId || request.HostId == actorId) &&
            (requestId == null || request.Id == requestId)
        orderby request.Status == "Pending" descending, request.StartsUtc
        select new RequestCard(request.Id, request.Dish, supplier.DisplayName, host.DisplayName, request.StartsUtc,
            request.PartySize, request.FeeMinor, request.CurrencyCode, currency.MinorUnitDigits, request.Status,
            request.DietaryNotes, request.DecisionReason, request.PrivateMeetingDetails, request.ServiceId, request.Version);

    public Task<List<PlaceOption>> PlacesAsync(CancellationToken ct) =>
        db.Places.AsNoTracking().Where(place => place.IsActive).OrderBy(place => place.EnglishName)
            .Select(place => new PlaceOption(place.PlaceId, place.EnglishName, place.ArabicName)).ToListAsync(ct);

    public Task<LocalHostProfile?> ProfileAsync(Guid hostId, CancellationToken ct) =>
        db.LocalHostProfiles.AsNoTracking().SingleOrDefaultAsync(profile => profile.Id == hostId, ct);

    public async Task<bool> SaveProfileAsync(Guid hostId, int placeId, string? dishes, string? availability,
        bool accepting, CancellationToken ct)
    {
        if (!await db.Places.AnyAsync(place => place.PlaceId == placeId && place.IsActive, ct)) return false;
        await using var transaction = await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable, ct);
        var profile = await db.LocalHostProfiles.SingleOrDefaultAsync(row => row.Id == hostId, ct);
        if (profile is null)
        {
            profile = new LocalHostProfile { Id = hostId, PlaceId = placeId };
            db.LocalHostProfiles.Add(profile);
        }
        profile.PlaceId = placeId;
        profile.TraditionalDishes = dishes;
        profile.ProfileNotes = availability;
        profile.AcceptingRequests = accepting;
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
        return true;
    }

    public Task<List<RequestCard>> ListAsync(Guid actorId, CancellationToken ct) => Cards(actorId).ToListAsync(ct);

    public Task<RequestCard?> FindAsync(Guid actorId, Guid id, CancellationToken ct) =>
        Cards(actorId, id).SingleOrDefaultAsync(ct);

    public async Task<Guid?> CreateAsync(Guid supplierId, Guid hostId, string dish, DateTime startsUtc,
        short partySize, long feeMinor, string? notes, string? privateMeetingDetails, CancellationToken ct)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        if (!await ApprovedHosts().AnyAsync(host => host.AccountId == hostId, ct)) return null;
        var request = new HostingRequest
        {
            Id = Guid.NewGuid(), SupplierId = supplierId, HostId = hostId, StartsUtc = startsUtc, PartySize = partySize,
            Dish = dish, FeeMinor = feeMinor, CurrencyCode = "JOD", Status = "Pending", DietaryNotes = notes,
            PrivateMeetingDetails = privateMeetingDetails
        };
        db.HostingRequests.Add(request);
        await db.SaveChangesAsync(ct);
        db.Conversations.Add(new Conversation
        {
            ConversationKind = "HostRequest", HostingRequestId = request.Id,
            ConversationParticipants =
            [
                new() { AccountId = supplierId },
                new() { AccountId = hostId }
            ]
        });
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
        return request.Id;
    }

    private IQueryable<ConversationParticipant> Membership(Guid actorId, Guid requestId) =>
        db.ConversationParticipants.Where(participant => participant.AccountId == actorId &&
            participant.Conversation.HostingRequestId == requestId && participant.Conversation.ConversationKind == "HostRequest" &&
            db.HostingRequests.Any(request => request.Id == requestId &&
                (request.SupplierId == actorId || request.HostId == actorId)));

    public async Task<List<ConversationAccess.ChatLine>> ReadChatAsync(Guid actorId, string role, Guid requestId, CancellationToken ct)
    {
        var id = await ChatIdAsync(actorId, role, requestId, ct);
        return id is Guid threadId ? await ConversationAccess.ReadAsync(db, actorId, threadId, ct) : [];
    }

    public async Task<bool> SendMessageAsync(Guid actorId, string role, Guid requestId, string body, CancellationToken ct)
    {
        var id = await ChatIdAsync(actorId, role, requestId, ct);
        if (id is null) return false;
        db.Messages.Add(new Message { ConversationId = id.Value, SenderId = actorId, Body = body });
        await db.SaveChangesAsync(ct);
        return true;
    }

    private Task<Guid?> ChatIdAsync(Guid actorId, string role, Guid requestId, CancellationToken ct)
    {
        var allowed = ConversationAccess.For(db, actorId, role);
        return Membership(actorId, requestId).Where(row => allowed.Any(member => member.ConversationId == row.ConversationId))
            .Select(row => (Guid?)row.ConversationId).SingleOrDefaultAsync(ct);
    }

    public async Task<bool> DecideAsync(Guid hostId, Guid requestId, string decision, string? reason, byte[] version, CancellationToken ct) =>
        await db.HostingRequests.Where(request => request.Id == requestId && request.HostId == hostId && request.Status == "Pending" && request.Version == version)
            .ExecuteUpdateAsync(set => set.SetProperty(request => request.Status, decision)
                .SetProperty(request => request.DecisionUtc, DateTime.UtcNow)
                .SetProperty(request => request.DecisionReason, reason), ct) == 1;
}
