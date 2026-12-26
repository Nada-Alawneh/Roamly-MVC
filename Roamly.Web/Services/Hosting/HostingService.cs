using Microsoft.EntityFrameworkCore;
using Roamly.Web.Data;
using Roamly.Web.Data.Entities;
using Roamly.Web.Services.Media;

namespace Roamly.Web.Services.Hosting;

public sealed class HostingService(RoamlyDbContext db, PhotoStore photos)
{
    public static TimeZoneInfo JordanTime { get; } = TimeZoneInfo.FindSystemTimeZoneById("Asia/Amman");

    public sealed record HostCard(Guid Id, string Name, string? Avatar, int? PlaceId, string? Area, string? ArabicArea, string? Town,
        HostDetails Details, int Hosted, IReadOnlyList<string> Photos)
    {
        /// <summary>Her home area first, then the others she cooks in.</summary>
        public IReadOnlyList<PlaceOption> Areas { get; init; } = [];
    }
    public sealed record PlaceOption(int Id, string EnglishName, string ArabicName);
    public sealed record RequestCard(Guid Id, string Dish, string Supplier, string Host, DateTime StartsUtc,
        short PartySize, long FeeMinor, string Currency, byte MinorUnitDigits, string Status, string? Notes,
        string? DecisionReason, string? PrivateMeetingDetails, Guid? ServiceId, byte[] Version, string? SupplierPhoto, string? HostPhoto)
    {
        public DateTime? CreatedUtc { get; init; }
        public int? PlaceId { get; init; }
        public string? Area { get; init; }
        public string? AreaArabic { get; init; }
    }

    /// <summary>Approved hosts who accept requests, with everything a supplier needs to choose one.</summary>
    public async Task<List<HostCard>> HostsAsync(CancellationToken ct, Guid? only = null)
    {
        var names = await db.Places.AsNoTracking().Where(place => place.IsActive)
            .ToDictionaryAsync(place => place.PlaceId, place => new PlaceOption(place.PlaceId, place.EnglishName, place.ArabicName), ct);
        return (await (from account in ApprovedHosts()
               where only == null || account.AccountId == only
               join profile in db.LocalHostProfiles.AsNoTracking() on account.AccountId equals profile.Id into profiles
               from profile in profiles.DefaultIfEmpty()
               join place in db.Places.AsNoTracking() on profile.PlaceId equals place.PlaceId into places
               from place in places.DefaultIfEmpty()
               orderby account.DisplayName
               select new { account.AccountId, account.DisplayName, account.AvatarStorageKey, account.HomeLocation, Place = place, Profile = profile,
                   Hosted = db.HostingRequests.Count(request => request.HostId == account.AccountId && request.Status == "Accepted") }).ToListAsync(ct))
            .Select(row => new HostCard(row.AccountId, row.DisplayName, row.AvatarStorageKey, row.Place?.PlaceId, row.Place?.EnglishName, row.Place?.ArabicName,
                row.HomeLocation, HostDetails.Read(row.Profile?.TraditionalDishes, row.Profile?.ProfileNotes), row.Hosted, photos.FoodPhotos(row.AccountId)))
            .Select(card => card with
            {
                Areas = card.Details.Places.Prepend(card.PlaceId ?? 0).Distinct().Where(names.ContainsKey).Select(id => names[id]).ToList()
            })
            .ToList();
    }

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
        select new RequestCard(request.Id, request.Dish, supplier.PartnerProfileAccount != null ? supplier.PartnerProfileAccount.BusinessName : supplier.DisplayName, host.DisplayName, request.StartsUtc,
            request.PartySize, request.FeeMinor, request.CurrencyCode, currency.MinorUnitDigits, request.Status,
            request.DietaryNotes, request.DecisionReason, request.PrivateMeetingDetails, request.ServiceId, request.Version,
            supplier.AvatarStorageKey, host.AvatarStorageKey)
        {
            CreatedUtc = request.CreatedUtc, PlaceId = request.PlaceId,
            Area = db.Places.Where(place => place.PlaceId == request.PlaceId).Select(place => place.EnglishName).FirstOrDefault(),
            AreaArabic = db.Places.Where(place => place.PlaceId == request.PlaceId).Select(place => place.ArabicName).FirstOrDefault()
        };

    /// <summary>Areas grouped by governorate, each one written with its governorate so the list is easy to scan.</summary>
    public async Task<List<PlaceOption>> PlacesAsync(CancellationToken ct)
    {
        var places = await db.Places.AsNoTracking().Where(place => place.IsActive)
            .Select(place => new { place.PlaceId, place.EnglishName, place.ArabicName, place.Governorate }).ToListAsync(ct);
        var arabic = places.GroupBy(place => place.EnglishName).ToDictionary(group => group.Key, group => group.First().ArabicName);
        arabic["Balqa"] = "البلقاء";
        return places.OrderBy(place => place.Governorate).ThenByDescending(place => place.EnglishName == place.Governorate).ThenBy(place => place.EnglishName)
            .Select(place => place.Governorate is null || place.EnglishName == place.Governorate || !arabic.TryGetValue(place.Governorate, out var area)
                ? new PlaceOption(place.PlaceId, place.EnglishName, place.ArabicName)
                : new PlaceOption(place.PlaceId, $"{place.Governorate} · {place.EnglishName}", $"{area} · {place.ArabicName}")).ToList();
    }

    /// <summary>The areas travelers already find offers in, plus any the host chose before.</summary>
    public Task<List<PlaceOption>> OfferedPlacesAsync(IReadOnlyList<int> chosen, CancellationToken ct) =>
        db.Places.AsNoTracking().Where(place => place.IsActive && (chosen.Contains(place.PlaceId) ||
                db.SupplierServices.Any(service => service.PlaceId == place.PlaceId && service.Status == "Published")))
            .OrderBy(place => place.EnglishName).Select(place => new PlaceOption(place.PlaceId, place.EnglishName, place.ArabicName)).ToListAsync(ct);

    public Task<LocalHostProfile?> ProfileAsync(Guid hostId, CancellationToken ct) =>
        db.LocalHostProfiles.AsNoTracking().SingleOrDefaultAsync(profile => profile.Id == hostId, ct);

    public async Task<bool> SaveProfileAsync(Guid hostId, int placeId, HostDetails details, bool accepting, CancellationToken ct)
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
        profile.TraditionalDishes = details.DishText;
        var others = await db.Places.Where(place => place.IsActive && place.PlaceId != placeId && details.Places.Contains(place.PlaceId))
            .Select(place => place.PlaceId).ToListAsync(ct);
        profile.ProfileNotes = (details with { Places = others }).NoteText;
        profile.AcceptingRequests = accepting;
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
        return true;
    }

    /// <summary>The areas she can be asked to cook in: her home area first, then the others she added.</summary>
    public async Task<IReadOnlyList<PlaceOption>> AreasAsync(Guid hostId, CancellationToken ct) =>
        (await HostsAsync(ct, hostId)).SingleOrDefault()?.Areas ?? [];

    public async Task<bool> CooksInAsync(Guid hostId, int placeId, CancellationToken ct) =>
        (await AreasAsync(hostId, ct)).Any(area => area.Id == placeId);

    public Task<List<RequestCard>> ListAsync(Guid actorId, CancellationToken ct) => Cards(actorId).ToListAsync(ct);

    public Task<RequestCard?> FindAsync(Guid actorId, Guid id, CancellationToken ct) =>
        Cards(actorId, id).SingleOrDefaultAsync(ct);

    public async Task<Guid?> CreateAsync(Guid supplierId, Guid hostId, string dish, DateTime startsUtc,
        short partySize, long feeMinor, string? notes, int placeId, CancellationToken ct)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        if (!await ApprovedHosts().AnyAsync(host => host.AccountId == hostId, ct) || !await CooksInAsync(hostId, placeId, ct)) return null;
        var request = new HostingRequest
        {
            Id = Guid.NewGuid(), SupplierId = supplierId, HostId = hostId, StartsUtc = startsUtc, PartySize = partySize,
            Dish = dish, PlaceId = placeId, FeeMinor = feeMinor, CurrencyCode = "JOD", Status = "Pending", DietaryNotes = notes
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
        await ConversationAccess.SendAsync(db, id.Value, actorId, body, ct);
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
