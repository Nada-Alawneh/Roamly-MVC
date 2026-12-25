using Microsoft.EntityFrameworkCore;
using Roamly.Web.Data;
using Roamly.Web.Data.Entities;
using Roamly.Web.Services.Catalog;
using Roamly.Web.Services.Hosting;
using static Roamly.Web.Services.Dashboards.DashboardBoard;

namespace Roamly.Web.Services.Dashboards;

/// <summary>Reads each account's dashboard from its own records. Amounts are in JOD, the currency bookings are paid in.</summary>
public sealed class DashboardService(RoamlyDbContext db, PackageChangeService changes)
{
    private const string Jod = "JOD";
    private const int TaskLimit = 4, RowLimit = 5;
    // One colour for each state on every dashboard.
    private const string Good = "#1f8f6b", Waits = "#b5811c", Ended = "#b8513a", Quiet = "#2a5fa8";

    private sealed record Sale(DateTime Utc, decimal Amount, Guid Offer, string Title, string? Arabic);

    public async Task<DashboardBoard> SupplierAsync(Account account, string? range, CancellationToken ct)
    {
        var (now, period) = Start(range);
        var id = account.AccountId;
        var tasks = await UnsignedAsync(id, now, ct);
        var prices = await db.CoordinationRequests.CountAsync(row => row.SupplierId == id && row.AgencyPackage.Status == "Draft" &&
            (row.Status == "Pending" || row.Status == "NeedsDetails"), ct);
        if (prices > 0) tasks.Add(new("Travel agencies waiting for your price", null, null, prices, "/agency/supplier", "Send your price"));
        return await PartnerAsync(account, period, now, tasks, "Supplier dashboard", "/supplier/overview",
            "/supplier/bookings", "Best services by earnings", [], ct);
    }

    public async Task<DashboardBoard> AgencyAsync(Account account, string? range, CancellationToken ct)
    {
        var (now, period) = Start(range);
        var id = account.AccountId;
        var today = JordanToday(now);
        var tasks = await UnsignedAsync(id, now, ct);
        tasks.AddRange(await changes.Threads(id, true).AsNoTracking()
            .Where(thread => thread.ConversationParticipants.Any(member => member.AccountId == id &&
                db.Messages.Any(message => message.ConversationId == thread.ConversationId && message.SenderId != id &&
                    (member.LastReadUtc == null || message.SentUtc > member.LastReadUtc))))
            .OrderByDescending(thread => db.Messages.Where(message => message.ConversationId == thread.ConversationId).Max(message => (DateTime?)message.SentUtc))
            .ThenBy(thread => thread.ConversationId).Take(TaskLimit)
            .Select(thread => new Waiting("New message from", new Name2(thread.Package!.Title, thread.Package.TitleArabic),
                thread.ConversationParticipants.Where(member => member.AccountId != id).Select(member => member.Account.DisplayName).FirstOrDefault() ?? "",
                null, "/package-changes/" + thread.ConversationId, "Open conversation")).ToListAsync(ct));
        tasks.AddRange(await db.CoordinationRequests.AsNoTracking()
            .Where(row => row.AgencyId == id && row.AgencyPackage.Status == "Draft" && row.Status == "Quoted" && row.QuoteExpiresUtc > now)
            .OrderBy(row => row.QuoteExpiresUtc).ThenBy(row => row.RequestId).Take(TaskLimit)
            .Select(row => new Waiting("New price from", new Name2(row.Activity, row.ActivityArabic), row.Supplier.BusinessName, null,
                "/agency/activity/" + row.RequestId, "Review supplier quote")).ToListAsync(ct));
        var seats = await db.AgencyPackages.AsNoTracking()
            .Where(row => row.AgencyId == id && row.Status == "Published" && row.StartDate >= today && row.Capacity > 0)
            .OrderBy(row => row.StartDate).ThenBy(row => row.PackageId).Take(RowLimit)
            .Select(row => new { row.Title, row.TitleArabic, row.Capacity,
                Booked = db.Bookings.Where(booking => booking.PackageId == row.PackageId && booking.Status == "Confirmed").Sum(booking => (int?)booking.PartySize) ?? 0 })
            .ToListAsync(ct);
        return await PartnerAsync(account, period, now, tasks, "Travel agency dashboard", "/agency",
            "/agency/bookings", "Best packages by earnings",
            [new("Seats booked in upcoming packages", "Published packages with a coming date appear here.", null,
                seats.Select(row => new Row(new(row.Title, row.TitleArabic), row.Booked, row.Capacity)).ToList())], ct);
    }

    // Every agreement this partner still has to sign: bookings first, because they expire, then package activities and hosting.
    private async Task<List<Waiting>> UnsignedAsync(Guid partner, DateTime now, CancellationToken ct)
    {
        var jordanNow = TimeZoneInfo.ConvertTimeFromUtc(now, Roamly.Web.Services.Hosting.HostingService.JordanTime);
        var tasks = await UnsignedBookingsAsync(partner, now, ct);
        tasks.AddRange(await db.CoordinationRequests.AsNoTracking()
            .Where(row => (row.SupplierId == partner || row.AgencyId == partner) && row.Status == "Confirmed" && row.ActivityLocalTime > jordanNow &&
                !db.AgreementSignatures.Any(signature => signature.AgreementKind == "activity" && signature.AgreementId == row.RequestId && signature.SignerId == partner))
            .OrderBy(row => row.ActivityLocalTime).ThenBy(row => row.RequestId).Take(TaskLimit)
            .Select(row => new Waiting("Sign the agreement with", new Name2(row.Activity, row.ActivityArabic),
                row.SupplierId == partner ? row.Agency.BusinessName : row.Supplier.BusinessName, null, "/agency/activity/" + row.RequestId, "Review and sign agreement")).ToListAsync(ct));
        tasks.AddRange(await UnsignedHostingAsync(partner, now, ct));
        // Many agreements are signed together on one page.
        var many = await db.CoordinationRequests.CountAsync(row => (row.SupplierId == partner || row.AgencyId == partner) && row.Status == "Confirmed" && row.ActivityLocalTime > jordanNow &&
            !db.AgreementSignatures.Any(signature => signature.AgreementKind == "activity" && signature.AgreementId == row.RequestId && signature.SignerId == partner), ct);
        if (many > 1) tasks.Insert(0, new Waiting("Agreements to sign", null, null, many, "/agreements/waiting", "Sign them together"));
        return tasks;
    }

    private async Task<List<Waiting>> UnsignedHostingAsync(Guid account, DateTime now, CancellationToken ct) =>
        await (from request in db.HostingRequests.AsNoTracking()
            join supplier in db.Accounts on request.SupplierId equals supplier.AccountId
            join host in db.Accounts on request.HostId equals host.AccountId
            where (request.SupplierId == account || request.HostId == account) && request.Status == "Accepted" && request.StartsUtc > now &&
                !db.AgreementSignatures.Any(signature => signature.AgreementKind == "hosting" && signature.AgreementId == request.Id && signature.SignerId == account)
            orderby request.StartsUtc, request.Id
            select new Waiting("Sign the agreement with", DishName(request.Dish), request.HostId == account ? supplier.DisplayName : host.DisplayName, null,
                "/hosting/" + request.Id, "Review and sign agreement")).Take(TaskLimit).ToListAsync(ct);

    private Task<List<Waiting>> UnsignedBookingsAsync(Guid partner, DateTime now, CancellationToken ct) =>
        db.Bookings.AsNoTracking().Where(row => row.PartnerId == partner &&
                row.Status == "PendingPayment" && row.PaymentMode != "None" && row.PaymentExpiresUtc > now &&
                !db.AgreementSignatures.Any(signature => signature.AgreementKind == "booking" &&
                    signature.AgreementId == row.BookingId && signature.SignerId == partner))
            .OrderBy(row => row.PaymentExpiresUtc).ThenBy(row => row.BookingId).Take(TaskLimit)
            .Select(row => new Waiting("Sign the agreement with", new Name2(row.SupplierService != null ? row.SupplierService.Title : row.AgencyPackage!.Title,
                    row.SupplierService != null ? row.SupplierService.TitleArabic : row.AgencyPackage!.TitleArabic),
                row.Traveler.DisplayName, null, "/agreements/booking/" + row.BookingId, "Review and sign agreement")).ToListAsync(ct);

    private async Task<DashboardBoard> PartnerAsync(Account account, DashboardPeriod period, DateTime now, List<Waiting> tasks, string title, string path,
        string bookingsPath, string bestTitle, IReadOnlyList<Ranking> extra, CancellationToken ct)
    {
        var id = account.AccountId;
        var today = JordanToday(now);
        // Earnings are this account's own share of paid bookings, including activities sold inside an agency's package.
        var sales = await (from payout in db.BookingPayouts.AsNoTracking()
            join booking in db.Bookings on payout.BookingId equals booking.BookingId
            where payout.BeneficiaryId == id && payout.CurrencyCode == Jod && booking.Status == "Confirmed" && booking.ConfirmedUtc >= period.PreviousStartUtc
            select new Sale(booking.ConfirmedUtc!.Value, payout.AmountMinor / 1000m, booking.ServiceId ?? booking.PackageId!.Value, 
                booking.SupplierService != null ? booking.SupplierService.Title : booking.AgencyPackage!.Title,
                booking.SupplierService != null ? booking.SupplierService.TitleArabic : booking.AgencyPackage!.TitleArabic)).ToListAsync(ct);
        var bookings = db.Bookings.AsNoTracking().Where(row => row.PartnerId == id);
        var confirmed = await bookings.Where(row => row.Status == "Confirmed" && row.ConfirmedUtc >= period.PreviousStartUtc)
            .Select(row => new { Utc = row.ConfirmedUtc!.Value, row.PartySize }).ToListAsync(ct);
        var coming = bookings.Where(row => row.Status == "Confirmed" && row.ServiceDate >= today);
        var visits = await coming.OrderBy(row => row.ServiceDate).ThenBy(row => row.BookingId).Take(RowLimit)
            .Select(row => new Visit(new Name2(row.SupplierService != null ? row.SupplierService.Title : row.AgencyPackage!.Title,
                    row.SupplierService != null ? row.SupplierService.TitleArabic : row.AgencyPackage!.TitleArabic),
                row.Traveler.DisplayName, row.ServiceDate, row.PartySize, "/agreements/booking/" + row.BookingId)).ToListAsync(ct);
        var name = await db.PartnerProfiles.AsNoTracking().Where(row => row.AccountId == id).Select(row => row.BusinessName).FirstOrDefaultAsync(ct);
        var inPeriod = sales.Where(row => row.Utc >= period.StartUtc).ToList();
        return new(title, name ?? account.DisplayName, path, period, tasks,
            [
                new("Your earnings", inPeriod.Sum(row => row.Amount), Jod, sales.Where(row => row.Utc < period.StartUtc).Sum(row => row.Amount), "/earnings"),
                new("Confirmed bookings", confirmed.Count(row => row.Utc >= period.StartUtc), null, confirmed.Count(row => row.Utc < period.StartUtc), bookingsPath),
                new("Travelers", confirmed.Where(row => row.Utc >= period.StartUtc).Sum(row => row.PartySize), null,
                    confirmed.Where(row => row.Utc < period.StartUtc).Sum(row => row.PartySize), bookingsPath),
                new("Upcoming bookings", await coming.CountAsync(ct), null, null, bookingsPath)
            ],
            [
                new("Your earnings", "Earnings appear here after a traveler pays.", Jod, false, period.Spread(inPeriod.Select(row => (row.Utc, row.Amount)))),
                new("Confirmed bookings", "Paid bookings appear here.", null, true, period.Spread(confirmed.Select(row => (row.Utc, 1m))))
            ],
            await StatusesAsync(bookings, period, now, ct),
            [
                new(bestTitle, "Earnings appear here after a traveler pays.", Jod, inPeriod.GroupBy(row => row.Offer)
                    .Select(group => new Row(new(group.First().Title, group.First().Arabic), group.Sum(row => row.Amount)))
                    .OrderByDescending(row => row.Value).Take(RowLimit).ToList()),
                ..extra
            ],
            new("Upcoming bookings", "Confirmed bookings with a coming date appear here.", bookingsPath, visits));
    }

    private static Name2 DishName(string dish) => new(dish, Roamly.Web.Services.Hosting.HostDetails.Find(dish)?.Arabic);

    public async Task<DashboardBoard> HostAsync(Account account, string? range, CancellationToken ct)
    {
        var (now, period) = Start(range);
        var requests = db.HostingRequests.AsNoTracking().Where(row => row.HostId == account.AccountId);
        var pending = requests.Where(row => row.Status == "Pending" && row.StartsUtc > now);
        var tasks = await (from request in pending
            join supplier in db.Accounts on request.SupplierId equals supplier.AccountId
            orderby request.StartsUtc, request.Id
            select new Waiting("New request from", DishName(request.Dish), supplier.DisplayName, null, "/hosting/" + request.Id, "Review request"))
            .Take(TaskLimit).ToListAsync(ct);
        tasks.AddRange(await UnsignedHostingAsync(account.AccountId, now, ct));
        var decided = await requests.Where(row => row.DecisionUtc >= period.PreviousStartUtc && (row.Status == "Accepted" || row.Status == "Rejected"))
            .Select(row => new { Utc = row.DecisionUtc!.Value, Accepted = row.Status == "Accepted", row.PartySize, row.Dish, Fee = row.CurrencyCode == Jod ? row.FeeMinor / 1000m : 0 })
            .ToListAsync(ct);
        var coming = requests.Where(row => row.Status == "Accepted" && row.StartsUtc > now);
        var visits = (await (from request in coming
            join supplier in db.Accounts on request.SupplierId equals supplier.AccountId
            orderby request.StartsUtc, request.Id
            select new { request.Id, request.Dish, Supplier = supplier.DisplayName, request.StartsUtc, request.PartySize }).Take(RowLimit).ToListAsync(ct))
            .Select(row => new Visit(DishName(row.Dish), row.Supplier, JordanToday(row.StartsUtc), row.PartySize, $"/hosting/{row.Id}")).ToList();
        var accepted = decided.Where(row => row.Accepted && row.Utc >= period.StartUtc).ToList();
        var before = decided.Where(row => row.Accepted && row.Utc < period.StartUtc).ToList();
        return new("Local host dashboard", account.DisplayName, "/hosting/overview", period, tasks,
            [
                new("Agreed hosting fees", accepted.Sum(row => row.Fee), Jod, before.Sum(row => row.Fee), "/hosting"),
                new("Accepted requests", accepted.Count, null, before.Count, "/hosting"),
                new("Guests", accepted.Sum(row => row.PartySize), null, before.Sum(row => row.PartySize), "/hosting"),
                new("Upcoming hosting", await coming.CountAsync(ct), null, null, "/hosting")
            ],
            [
                new("Agreed hosting fees", "Fees appear here after you accept a request.", Jod, false, period.Spread(accepted.Select(row => (row.Utc, row.Fee)))),
                new("Guests", "Guests appear here after you accept a request.", null, true, period.Spread(accepted.Select(row => (row.Utc, (decimal)row.PartySize))))
            ],
            new("Hosting requests by status", "Requests from suppliers appear here.",
            [
                new("Accepted", accepted.Count, Good),
                new("Pending", await pending.CountAsync(ct), Waits),
                new("Rejected", decided.Count(row => !row.Accepted && row.Utc >= period.StartUtc), Ended)
            ]),
            [new("Dishes by agreed fees", "Fees appear here after you accept a request.", Jod, accepted.GroupBy(row => row.Dish.Trim(), StringComparer.OrdinalIgnoreCase)
                .Select(group => new Row(DishName(group.Key), group.Sum(row => row.Fee))).OrderByDescending(row => row.Value).Take(RowLimit).ToList())],
            new("Upcoming hosting", "Accepted requests with a coming date appear here.", "/hosting", visits));
    }

    public async Task<DashboardBoard> AdminAsync(Account account, string? range, CancellationToken ct)
    {
        var (now, period) = Start(range);
        List<Waiting> tasks = [];
        // The same rule as the accounts page: the latest review is open and the email is confirmed.
        var applications = await db.Accounts.CountAsync(row => (row.RoleCode == "Supplier" || row.RoleCode == "Agency" || row.RoleCode == "Host") &&
            db.Users.Any(user => user.AccountId == row.AccountId && user.EmailConfirmed) &&
            db.AccountReviews.Where(review => review.AccountId == row.AccountId).OrderByDescending(review => review.CreatedUtc)
                .ThenByDescending(review => review.Id).Select(review => review.Status).FirstOrDefault() == "Pending", ct);
        var refunds = await db.BookingRefunds.CountAsync(row => row.Status == "Requested", ct);
        if (applications > 0) tasks.Add(new("Applications awaiting review", null, null, applications, "/admin/account-reviews?status=Pending", "Review"));
        if (refunds > 0) tasks.Add(new("Refund requests awaiting a decision", null, null, refunds, "/refunds", "Review"));

        var confirmed = await db.Bookings.AsNoTracking().Where(row => row.Status == "Confirmed" && row.ConfirmedUtc >= period.PreviousStartUtc && row.CurrencyCode == Jod)
            .Select(row => new { Utc = row.ConfirmedUtc!.Value, row.PartnerId, Gross = row.GrossMinor / 1000m, Commission = (row.CommissionMinor ?? 0) / 1000m,
                Place = row.SupplierService != null ? row.SupplierService.Place.EnglishName : row.AgencyPackage!.Place.EnglishName,
                PlaceArabic = row.SupplierService != null ? row.SupplierService.Place.ArabicName : row.AgencyPackage!.Place.ArabicName }).ToListAsync(ct);
        var current = confirmed.Where(row => row.Utc >= period.StartUtc).ToList();
        var before = confirmed.Where(row => row.Utc < period.StartUtc).ToList();
        var partners = current.GroupBy(row => row.PartnerId).Select(group => new { group.Key, Total = group.Sum(row => row.Gross) })
            .OrderByDescending(row => row.Total).Take(RowLimit).ToList();
        var partnerIds = partners.Select(row => row.Key).ToList();
        var names = await db.Accounts.AsNoTracking().Where(row => partnerIds.Contains(row.AccountId))
            .Select(row => new { row.AccountId, Name = row.PartnerProfileAccount != null ? row.PartnerProfileAccount.BusinessName : row.DisplayName })
            .ToDictionaryAsync(row => row.AccountId, row => row.Name, ct);
        // Partner plans are sold in more than one currency, so the sums stay apart.
        var plans = (await db.PlanPurchases.AsNoTracking().Where(row => row.PaidUtc >= period.StartUtc && row.Status == "Paid")
                .GroupBy(row => new { row.CurrencyCode, row.CurrencyCodeNavigation.MinorUnitDigits })
                .Select(group => new { group.Key.CurrencyCode, group.Key.MinorUnitDigits, Total = group.Sum(row => row.AmountMinor) }).ToListAsync(ct))
            .Select(row => (Value: row.Total / (decimal)Math.Pow(10, row.MinorUnitDigits), Unit: row.CurrencyCode)).OrderByDescending(row => row.Value).ToList();
        var joined = await db.Accounts.CountAsync(row => row.CreatedUtc >= period.StartUtc, ct);
        var roles = await db.Accounts.AsNoTracking().GroupBy(row => row.RoleCode).Select(group => new { group.Key, Count = group.Count() }).ToDictionaryAsync(row => row.Key, row => row.Count, ct);
        List<DashboardBoard.Summary> glance =
        [
            new("People", "/admin/account-reviews",
            [
                ("Travelers", roles.GetValueOrDefault("Traveler")), ("Suppliers", roles.GetValueOrDefault("Supplier")),
                ("Travel agencies", roles.GetValueOrDefault("Agency")), ("Local hosts", roles.GetValueOrDefault("Host")),
                ("Waiting for approval", applications), ("Suspended", await db.Accounts.CountAsync(row => row.IsSuspended, ct))
            ]),
            new("Catalog", "/admin/cases?kind=Services",
            [
                ("Published services", await db.SupplierServices.CountAsync(row => row.Status == "Published", ct)),
                ("Draft services", await db.SupplierServices.CountAsync(row => row.Status == "Draft", ct)),
                ("Published packages", await db.AgencyPackages.CountAsync(row => row.Status == "Published", ct)),
                ("Draft packages", await db.AgencyPackages.CountAsync(row => row.Status == "Draft", ct)),
                ("Places with offers", await db.SupplierServices.Where(row => row.Status == "Published").Select(row => row.PlaceId)
                    .Union(db.AgencyPackages.Where(row => row.Status == "Published").Select(row => row.PlaceId)).CountAsync(ct))
            ]),
            new("Bookings and money", "/admin/cases?kind=Bookings",
            [
                ("All bookings", await db.Bookings.CountAsync(ct)),
                ("Confirmed bookings", await db.Bookings.CountAsync(row => row.Status == "Confirmed", ct)),
                ("Payment pending", await db.Bookings.CountAsync(row => row.Status == "PendingPayment" && row.PaymentExpiresUtc > now, ct)),
                ("Cancelled", await db.Bookings.CountAsync(row => row.Status == "Cancelled", ct)),
                ("Refund requests awaiting a decision", refunds),
                ("Paid invoices", await db.PaymentShares.CountAsync(row => row.PaidUtc != null, ct) + await db.PlanPurchases.CountAsync(row => row.Status == "Paid", ct))
            ]),
            new("Activity", "/admin/cases?kind=Hosting",
            [
                ("Hosting requests", await db.HostingRequests.CountAsync(ct)),
                ("Agency activity requests", await db.CoordinationRequests.CountAsync(ct)),
                ("Saved trips", await db.TripPlans.CountAsync(ct)),
                ("Conversations", await db.Conversations.CountAsync(ct)),
                ("Community posts", await db.CommunityPosts.CountAsync(ct)),
                ("Signed agreements", await db.AgreementSignatures.CountAsync(ct))
            ])
        ];
        return new("Admin dashboard", account.DisplayName, "/admin/overview", period, tasks,
            [
                new("Roamly commission", current.Sum(row => row.Commission), Jod, before.Sum(row => row.Commission), "/billing"),
                new("Partner plans and fees", plans.Count > 0 ? plans[0].Value : 0, plans.Count > 0 ? plans[0].Unit : Jod, null, "/billing", plans.Skip(1).ToList()),
                new("Confirmed bookings", current.Count, null, before.Count, "/admin/cases"),
                new("New accounts", joined, null, await db.Accounts.CountAsync(row => row.CreatedUtc >= period.PreviousStartUtc && row.CreatedUtc < period.StartUtc, ct),
                    "/admin/account-reviews")
            ],
            [
                new("Roamly commission", "Commission appears here after a traveler pays.", Jod, false, period.Spread(current.Select(row => (row.Utc, row.Commission)))),
                new("Confirmed bookings", "Paid bookings appear here.", null, true, period.Spread(current.Select(row => (row.Utc, 1m))))
            ],
            await StatusesAsync(db.Bookings.AsNoTracking(), period, now, ct),
            [
                new("Top partners by booking value", "Paid bookings appear here.", Jod,
                    partners.Select(row => new Row(new(names.GetValueOrDefault(row.Key, "")), row.Total)).ToList()),
                new("Top destinations by booking value", "Paid bookings appear here.", Jod, current.GroupBy(row => (row.Place, row.PlaceArabic))
                    .Select(group => new Row(new(group.Key.Place, group.Key.PlaceArabic), group.Sum(row => row.Gross))).OrderByDescending(row => row.Value).Take(RowLimit).ToList()),
                new("All accounts by type", "", null, new[] { ("Traveler", "Travelers"), ("Supplier", "Suppliers"), ("Agency", "Travel agencies"), ("Host", "Local hosts") }
                    .Select(role => new Row(new(role.Item2), roles.GetValueOrDefault(role.Item1), null, true)).ToList())
            ], null, glance);
    }

    private static async Task<Shares> StatusesAsync(IQueryable<Booking> bookings, DashboardPeriod period, DateTime now, CancellationToken ct)
    {
        var counts = (await bookings.Where(row => row.CreatedUtc >= period.StartUtc)
                .GroupBy(row => row.Status == "PendingPayment" && row.PaymentExpiresUtc <= now ? "Expired" : row.Status)
                .Select(group => new { group.Key, Count = group.Count() }).ToListAsync(ct)).ToDictionary(row => row.Key, row => row.Count);
        return new("Bookings by status", "New bookings appear here.",
        [
            new("Confirmed", counts.GetValueOrDefault("Confirmed"), Good),
            new("Payment pending", counts.GetValueOrDefault("PendingPayment"), Waits),
            new("Cancelled", counts.GetValueOrDefault("Cancelled"), Ended),
            new("Expired", counts.GetValueOrDefault("Expired"), Quiet)
        ]);
    }

    private static (DateTime Now, DashboardPeriod Period) Start(string? range)
    {
        var now = DateTime.UtcNow;
        return (now, new DashboardPeriod(range, now, HostingService.JordanTime));
    }

    private static DateOnly JordanToday(DateTime utc) =>
        DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(utc, DateTimeKind.Utc), HostingService.JordanTime));
}
