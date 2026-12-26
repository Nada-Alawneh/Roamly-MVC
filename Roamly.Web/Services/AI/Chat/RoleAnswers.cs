using System.Globalization;
using System.Text;
using Microsoft.EntityFrameworkCore;
using Roamly.Web.Data;
using Roamly.Web.Services.Catalog;
using Roamly.Web.Services.Hosting;

namespace Roamly.Web.Services.AI;

// Exact answers about the signed-in account's own records. Every query is scoped to the owner and role,
// so numbers, statuses and amounts come from the database and never from the language model.
public sealed class RoleAnswers(RoamlyDbContext db, SupplierCatalogService catalog, HostAnswers host)
{
    private const int Shown = 6;

    private static readonly Dictionary<string, string> Statuses = new()
    {
        ["Draft"] = "مسودة", ["Published"] = "منشورة", ["Pending"] = "قيد الانتظار", ["PendingPayment"] = "بانتظار الدفع", ["PendingSignature"] = "بانتظار التوقيع",
        ["Confirmed"] = "مؤكد", ["Cancelled"] = "ملغي", ["Expired"] = "منتهي", ["Accepted"] = "مقبول", ["Rejected"] = "مرفوض",
        ["Declined"] = "مرفوض", ["Approved"] = "مقبول", ["Quoted"] = "وصل عرض سعر", ["NeedsDetails"] = "بحاجة لتوضيح",
        ["Settled"] = "تم التحويل", ["Failed"] = "تعذّر التحويل", ["Reversed"] = "معكوس", ["Refunded"] = "تم الاسترداد",
        ["Monthly"] = "اشتراك شهري", ["Annual"] = "اشتراك سنوي", ["Registration"] = "رسوم التسجيل",
        ["Paid"] = "مدفوع", ["Requested"] = "بانتظار المراجعة"
    };

    public static bool IsHotelQuestion(string text) => Has(Normalize(text), "hotel", "lodging", "resort", "فندق", "فنادق", "اوتيل", "هوتيل");

    // Questions about a destination are answered from the reviewed guide text, not from the model.
    public static string? Place(string question, bool arabic)
    {
        var q = Normalize(question);
        if (!Has(q, "see", "visit", "about", "tell me", "what is", "اشوف", "ازور", "زياره", "احكيلي", "معلومات", "شو في", "ايش في")
            || Has(q, "package", "service", "offer", "book", "price", "trip", "باق", "خدم", "عرض", "عروض", "حجز", "سعر", "رحل", "فندق", "hotel"))
            return null;
        var stop = Roamly.Web.Controllers.JordanGuideController.Stops.FirstOrDefault(row =>
            q.Contains(Normalize(row.Name), StringComparison.Ordinal) || q.Contains(Normalize(row.ArabicName), StringComparison.Ordinal));
        return stop is null ? null : arabic ? $"{stop.ArabicName}\n{stop.ArabicDescription}" : $"{stop.Name}\n{stop.Description}";
    }

    public static bool AsksForOthers(string question) => Has(Normalize(question), "all users", "all accounts", "other users",
        "other accounts", "applications", "كل المستخدمين", "كل الحسابات", "حسابات الناس", "طلبات التسجيل", "طلبات الانتساب");

    public async Task<string?> Find(string role, Guid owner, string question, bool recordSelected, bool arabic, CancellationToken ct)
    {
        if (role == "Host" && await host.Find(owner, question, arabic, ct) is { } answer) return answer;
        var q = Normalize(question);
        // Writing help and how-to questions belong to the assistant, not to a record lookup.
        if (Has(q, "draft", "write", "improve", "describe", "suggest", "how do i", "how can i", "اكتب", "صيغ", "حسن", "اوصف", "اقترح", "كيف "))
            return null;
        // With one record chosen, only an explicit "all / my / how many" question is about the whole account.
        if (recordSelected && !Has(q, "my ", "all ", "how many", "كم عدد", "كل ", "عندي", "تبعتي", "تبعي"))
            return null;

        string? topic =
            Has(q, "summary", "overview", "ملخص حسابي", "ملخص المنصة", "ملخص اليوم", "شو عندي", "وضع حسابي", "my account") ? "summary" :
            Has(q, "refund", "استرداد") ? "refunds" :
            Has(q, "unread", "messages", "رساله", "رسائل") ? "messages" :
            Has(q, "subscription", "اشتراك") ? "subscription" :
            Has(q, "invoice", "receipt", "payment", "paid", "earn", "payout", "transfer", "revenue", "commission", "my fees",
                "فاتور", "فواتير", "دفعات", "دفعت", "مستحق", "ارباح", "تحويل", "عمول", "دخلي", "كسبت") ? "money" :
            role == "Admin" && Has(q, "application", "account", "users", "طلبات التسجيل", "طلبات الانتساب", "حسابات", "مستخدم") ? "accounts" :
            Has(q, "booking", "reservation", "حجز", "حجوز") ? "bookings" :
            role == "Traveler" && Has(q, "saved trip", "my trips", "saved plan", "itinerar", "رحلاتي", "رحله محفوظ", "محفوظ", "خططي") ? "trips" :
            role is "Traveler" or "Agency" && Has(q, "package", "باق", "بكج") ? "packages" :
            role is "Traveler" or "Supplier" && Has(q, "services", "experiences", "خدمات", "تجارب") ? "services" :
            role is "Host" or "Supplier" or "Agency" && Has(q, "requests", "طلبات") ? "requests" : null;
        if (topic is null) return null;

        if (topic == "summary")
        {
            string[] parts = role switch
            {
                "Traveler" => ["trips", "bookings", "money", "messages"],
                "Supplier" => ["services", "bookings", "requests", "money", "messages"],
                "Agency" => ["packages", "bookings", "requests", "money", "messages"],
                "Host" => ["requests", "money", "messages"],
                _ => ["accounts", "bookings", "refunds", "money", "messages"]
            };
            var all = new List<string>();
            foreach (var part in parts)
                if (await Section(part, role, owner, arabic, 0, ct) is { } section)
                    all.AddRange(section.Split('\n', StringSplitOptions.RemoveEmptyEntries).Select(line => "• " + line));
            // The summary is short on purpose: what is waiting, then one number for each part. Each part has its own question for details.
            return await Waiting(role, owner, arabic, ct) + "\n\n" + (role == "Admin" ? arabic ? "المنصة بالأرقام:" : "The platform in numbers:" : arabic ? "حسابك بالأرقام:" : "Your account in numbers:") + "\n" + string.Join('\n', all);
        }
        return await Section(topic, role, owner, arabic, Shown, ct);
    }

    private async Task<string?> Section(string topic, string role, Guid owner, bool arabic, int take, CancellationToken ct)
    {
        string T(string english, string translated) => arabic ? translated : english;
        string S(string status) => arabic ? Statuses.GetValueOrDefault(status, status)
            : status == "PendingPayment" ? "Payment pending" : status == "PendingSignature" ? "Waiting for signatures" : status;
        var digits = await db.Currencies.AsNoTracking().ToDictionaryAsync(row => row.Code, row => row.MinorUnitDigits, ct);
        string Money(long minor, string currency) =>
            (minor / (decimal)Math.Pow(10, digits.GetValueOrDefault(currency, (byte)3))).ToString("0.###", CultureInfo.InvariantCulture)
            + " " + (arabic && currency == "JOD" ? "د.أ." : currency);
        var culture = CultureInfo.GetCultureInfo(arabic ? "ar-JO" : "en-GB");
        string Day(DateOnly? date) => date?.ToString("d MMMM yyyy", culture) ?? "-";
        string List(string title, int total, IEnumerable<string> lines)
        {
            if (total == 0 && take > 0) return $"{title}: {T("none yet", "ما في لسه")}";
            var result = new StringBuilder($"{title}: {total}");
            var shown = 0;
            foreach (var line in lines.Take(take)) { result.Append("\n• ").Append(line); shown++; }
            if (total > shown && shown > 0) result.Append('\n').Append(T($"and {total - shown} more", $"وكمان {total - shown}"));
            return result.ToString();
        }

        switch (topic)
        {
            case "trips" when role == "Traveler":
            {
                var rows = db.TripPlans.AsNoTracking().Where(row => row.TravelerId == owner);
                var items = await rows.OrderByDescending(row => row.SavedUtc).Take(take)
                    .Select(row => new { row.Title, row.StartDate, row.Travelers }).ToListAsync(ct);
                return List(T("Saved trips in My Trips", "رحلاتك المحفوظة"), await rows.CountAsync(ct),
                    items.Select(row => $"{row.Title} · {Day(row.StartDate)} · {T("travelers", "مسافرين")}: {row.Travelers}"));
            }
            case "bookings" when role != "Host":
            {
                var rows = db.Bookings.AsNoTracking().Where(row => role == "Admin" ||
                    (role == "Traveler" ? row.TravelerId == owner : row.PartnerId == owner));
                var items = await rows.OrderByDescending(row => row.CreatedUtc).Take(take)
                    .Select(row => new { row.BookingId, row.OfferTitle, row.ServiceDate, row.GrossMinor, row.CurrencyCode,
                        Status = row.Status == "PendingPayment" && row.PaymentExpiresUtc <= DateTime.UtcNow ? "Expired"
                        // Payment opens after both sides sign, so an open booking says which of the two it is waiting for.
                        : row.Status == "PendingPayment" && db.AgreementSignatures.Count(sign => sign.AgreementKind == "booking" && sign.AgreementId == row.BookingId) < 2 ? "PendingSignature"
                        : row.Status }).ToListAsync(ct);
                var titles = await Titles(items.Select(row => row.BookingId));
                return List(T("Bookings", "الحجوزات"), await rows.CountAsync(ct),
                    items.Select(row => $"{titles.GetValueOrDefault(row.BookingId, row.OfferTitle)} · {Day(row.ServiceDate)} · {S(row.Status)} · {Money(row.GrossMinor, row.CurrencyCode)}"));
            }
            case "packages":
            {
                var rows = role == "Agency" ? db.AgencyPackages.AsNoTracking().Where(row => row.AgencyId == owner)
                    : AgencyPackageAvailability.Published(db, DateTime.UtcNow).AsNoTracking();
                var items = await rows.OrderBy(row => row.StartDate).Take(take).Select(row => new
                    { row.PackageId, row.Title, row.TitleArabic, row.StartDate, row.Status, row.PriceMinor, row.CurrencyCode }).ToListAsync(ct);
                var seats = await SeatAvailability.Packages(db, items.Select(row => row.PackageId).ToArray(), null, ct);
                string Room(Guid id) => seats.GetValueOrDefault(id) is not { } room ? "" : room.Full ? " · " + T(room.English, room.Arabic) : $" · {T("seats", "المقاعد")}: {T(room.English, room.Arabic)}";
                return List(role == "Agency" ? T("Your packages", "باقاتك") : T("Published packages", "الباقات المنشورة"),
                    await rows.CountAsync(ct), items.Select(row =>
                        $"{(arabic ? row.TitleArabic ?? row.Title : row.Title)} · {Day(row.StartDate)}" +
                        (role == "Agency" ? $" · {S(row.Status)}" : "") + $" · {Money(row.PriceMinor, row.CurrencyCode)}" + (role == "Traveler" || row.Status == "Published" ? Room(row.PackageId) : "")));
            }
            case "services" when role == "Supplier":
            {
                var rows = db.SupplierServices.AsNoTracking().Where(row => row.SupplierId == owner);
                var items = await rows.OrderByDescending(row => row.UpdatedUtc).Take(take).Select(row => new
                    { row.Title, row.TitleArabic, row.Status, row.Capacity, row.PriceMinor, row.CurrencyCode }).ToListAsync(ct);
                return List(T("Your services", "خدماتك"), await rows.CountAsync(ct), items.Select(row =>
                    $"{(arabic ? row.TitleArabic ?? row.Title : row.Title)} · {S(row.Status)} · {Money(row.PriceMinor, row.CurrencyCode)} · {T("capacity", "السعة")}: {row.Capacity?.ToString() ?? "-"}"));
            }
            case "services" when role == "Traveler":
            {
                var rows = (await catalog.PublicAsync(ct)).Where(row => row.PriceMinor > 0).ToList();
                return List(T("Published local services", "الخدمات المحلية المنشورة"), rows.Count, rows.Select(row =>
                    $"{(arabic ? row.TitleArabic ?? row.Title : row.Title)} · {(arabic ? row.ArabicPlace : row.Place)} · {Money(row.PriceMinor, row.Currency)}"));
            }
            case "requests" when role is "Host" or "Supplier":
            {
                var rows = db.HostingRequests.AsNoTracking().Where(row => role == "Host" ? row.HostId == owner : row.SupplierId == owner);
                var items = await rows.OrderByDescending(row => row.StartsUtc).Take(take).Select(row => new
                    { row.Dish, row.StartsUtc, row.PartySize, row.Status, row.FeeMinor, row.CurrencyCode }).ToListAsync(ct);
                var hosting = List(T("Hosting requests", "طلبات الاستضافة"), await rows.CountAsync(ct), items.Select(row =>
                    $"{(arabic ? HostDetails.Find(row.Dish)?.Arabic ?? row.Dish : row.Dish)} · {Time(TimeZoneInfo.ConvertTimeFromUtc(row.StartsUtc, HostingService.JordanTime))} · {T("guests", "ضيوف")}: {row.PartySize} · {S(row.Status)} · {Money(row.FeeMinor, row.CurrencyCode)}"));
                return role == "Host" ? hosting : hosting + "\n\n" + await Activities(row => row.SupplierId == owner);
            }
            case "requests" when role == "Agency":
                return await Activities(row => row.AgencyId == owner);
            case "money":
            {
                var lines = new List<string>();
                if (role is "Traveler" or "Admin")
                {
                    var paid = db.PaymentShares.AsNoTracking().Where(row => row.PaidUtc != null && (role == "Admin" || row.PayerId == owner));
                    var items = await paid.OrderByDescending(row => row.PaidUtc).Take(take)
                        .Select(row => new { row.BookingId, row.Booking.OfferTitle, row.AmountMinor, row.Booking.CurrencyCode, row.PaidUtc }).ToListAsync(ct);
                    var titles = await Titles(items.Select(row => row.BookingId));
                    lines.Add(List(T("Paid booking invoices", "فواتير الحجوزات المدفوعة"), await paid.CountAsync(ct), items.Select(row =>
                        $"{titles.GetValueOrDefault(row.BookingId, row.OfferTitle)} · {Day(DateOnly.FromDateTime(row.PaidUtc!.Value))} · {Money(row.AmountMinor, row.CurrencyCode)}")));
                }
                if (role is "Supplier" or "Agency" or "Host")
                {
                    var payouts = await db.BookingPayouts.AsNoTracking().Where(row => row.BeneficiaryId == owner)
                        .Join(db.Bookings, payout => payout.BookingId, booking => booking.BookingId,
                            (payout, booking) => new { booking.BookingId, booking.OfferTitle, payout.AmountMinor, payout.CurrencyCode, payout.Status, payout.CreatedUtc })
                        .OrderByDescending(row => row.CreatedUtc).ToListAsync(ct);
                    var titles = await Titles(payouts.Take(take).Select(row => row.BookingId));
                    var received = payouts.Where(row => row.Status == "Settled").GroupBy(row => row.CurrencyCode)
                        .Select(group => Money(group.Sum(row => row.AmountMinor), group.Key)).ToArray();
                    lines.Add(List(T("Transfers to you", "التحويلات إلك"), payouts.Count, payouts.Select(row =>
                        $"{titles.GetValueOrDefault(row.BookingId, row.OfferTitle)} · {Money(row.AmountMinor, row.CurrencyCode)} · {S(row.Status)}"))
                        + (received.Length == 0 ? "" : "\n" + T("Total received: ", "مجموع المستلم: ") + string.Join(" + ", received)));
                }
                if (role is "Admin")
                {
                    var commission = await db.Bookings.AsNoTracking()
                        .Where(row => row.CommissionMinor > 0 && row.Status == "Confirmed" && row.PaymentShares.Any(share => share.PaidUtc != null))
                        .GroupBy(row => row.CurrencyCode).Select(group => new { group.Key, Total = group.Sum(row => row.CommissionMinor!.Value) }).ToListAsync(ct);
                    lines.Add(T("Platform commission: ", "عمولة المنصة: ") + (commission.Count == 0 ? "0"
                        : string.Join(" + ", commission.Select(row => Money(row.Total, row.Key)))));
                }
                if (role is "Supplier" or "Agency")
                    lines.Add(await Section("subscription", role, owner, arabic, take, ct) ?? "");
                if (take > 0) lines.Add(T("Open Billing and receipts to view or print each invoice.", "افتح «الفواتير والإيصالات» لعرض كل فاتورة أو طباعتها."));
                return string.Join("\n\n", lines.Where(line => line.Length > 0));
            }
            case "subscription" when role is "Traveler" or "Supplier" or "Agency":
            {
                var rows = db.PlanPurchases.AsNoTracking().Where(row => row.AccountId == owner && row.Status == "Paid");
                var items = await rows.OrderByDescending(row => row.PaidUtc).Take(take).Select(row => new
                    { row.PlanCodeNavigation.DisplayName, row.AmountMinor, row.CurrencyCode, row.EndsUtc }).ToListAsync(ct);
                // Travelers have no subscription. Purchases made before planning became free still have invoices.
                if (role == "Traveler" && items.Count == 0) return RoamlyHelp.TravelerPricing(arabic);
                return List(T("Plan and subscription invoices", "فواتير الاشتراك والخطط"), await rows.CountAsync(ct), items.Select(row =>
                    $"{S(row.DisplayName)} · {Money(row.AmountMinor, row.CurrencyCode)}" +
                    (row.EndsUtc is DateTime end ? $" · {T("until", "لغاية")} {Day(DateOnly.FromDateTime(end))}" : "")));
            }
            case "refunds" when role is "Traveler" or "Admin" or "Supplier" or "Agency":
            {
                var rows = db.BookingRefunds.AsNoTracking().Where(row => role == "Admin" ||
                    (role == "Traveler" ? row.Booking.TravelerId == owner : row.Booking.PartnerId == owner));
                var items = await rows.OrderByDescending(row => row.RequestedUtc).Take(take)
                    .Select(row => new { row.BookingId, row.Booking.OfferTitle, row.AmountMinor, row.Booking.CurrencyCode, row.Status }).ToListAsync(ct);
                var titles = await Titles(items.Select(row => row.BookingId));
                return List(T("Refund requests", "طلبات الاسترداد"), await rows.CountAsync(ct), items.Select(row =>
                    $"{titles.GetValueOrDefault(row.BookingId, row.OfferTitle)} · {Money(row.AmountMinor, row.CurrencyCode)} · {S(row.Status)}"));
            }
            case "messages":
            {
                var unread = await (from member in db.ConversationParticipants.AsNoTracking()
                    where member.AccountId == owner
                    from message in db.Messages
                    where message.ConversationId == member.ConversationId && message.SenderId != owner &&
                        (member.LastReadUtc == null || message.SentUtc > member.LastReadUtc) &&
                        (member.HiddenUtc == null || message.SentUtc > member.HiddenUtc)
                    select message.MessageId).CountAsync(ct);
                return T($"Unread messages: {unread}", $"الرسائل غير المقروءة: {unread}");
            }
            case "accounts" when role == "Admin":
            {
                var reviews = await db.AccountReviews.AsNoTracking()
                    .Join(db.Accounts, review => review.AccountId, account => account.AccountId,
                        (review, account) => new { account.DisplayName, account.RoleCode, review.Status, review.CreatedUtc })
                    .OrderByDescending(row => row.CreatedUtc).ToListAsync(ct);
                var pending = reviews.Where(row => row.Status == "Pending").ToList();
                var totals = await db.Accounts.AsNoTracking().GroupBy(row => row.RoleCode)
                    .Select(group => new { group.Key, Count = group.Count() }).ToListAsync(ct);
                string Role(string code) => !arabic ? code : code switch
                {
                    "Traveler" => "مسافر", "Supplier" => "مزوّد", "Agency" => "مكتب سياحة", "Host" => "مضيفة", _ => "مشرف"
                };
                return List(T("Applications awaiting review", "طلبات بانتظار المراجعة"), pending.Count,
                        pending.Select(row => $"{row.DisplayName} · {Role(row.RoleCode)}"))
                    + "\n" + T("Accounts by role: ", "الحسابات حسب النوع: ")
                    + string.Join(arabic ? "، " : ", ", totals.Select(row => $"{Role(row.Key)} {row.Count}"));
            }
            default: return null;
        }

        string Time(DateTime local) => local.ToString("d MMMM yyyy", culture) + T(" at ", " الساعة ") + local.ToString("HH:mm", CultureInfo.InvariantCulture);
        async Task<Dictionary<Guid, string>> Titles(IEnumerable<Guid> bookings) => arabic ? await BookingContent.ArabicTitlesAsync(db, bookings, ct) : [];
        async Task<string> Activities(System.Linq.Expressions.Expression<Func<Data.Entities.CoordinationRequest, bool>> mine)
        {
            var rows = db.CoordinationRequests.AsNoTracking().Where(mine);
            var items = await rows.OrderByDescending(row => row.ActivityLocalTime).Take(take)
                .Select(row => new { Activity = arabic ? row.ActivityArabic ?? row.Activity : row.Activity, row.ActivityLocalTime, row.GroupSize, row.Status }).ToListAsync(ct);
            return List(T("Agency activity requests", "طلبات أنشطة المكاتب"), await rows.CountAsync(ct), items.Select(row =>
                $"{row.Activity} · {Time(row.ActivityLocalTime)} · {T("group", "المجموعة")}: {row.GroupSize} · {S(row.Status)}"));
        }
    }

    /// <summary>A program from the agency's own packages: the package closest to the words of the question, day by day, exactly as saved.</summary>
    public async Task<string?> Program(Guid owner, string question, bool arabic, CancellationToken ct)
    {
        var q = Normalize(question);
        if (!Has(q, "program", "itinerary", "برنامج")) return null;
        static string Stem(string word) => word.Length > 4 && word[0] is 'ب' or 'و' ? Trim(word[1..]) : Trim(word);
        static string Trim(string word) => word.StartsWith("ال", StringComparison.Ordinal) ? word[2..] : word;
        static HashSet<string> Words(string text) => Normalize(text).Split([' ', ':', ',', '،', '-', '.', '?', '؟'], StringSplitOptions.RemoveEmptyEntries)
            .Select(Stem).Where(word => word.Length > 2).ToHashSet();
        var wanted = Words(question);
        wanted.ExceptWith(["برنامج", "باقاتي", "اقترح", "program", "package", "packages", "suggest", "from", "the", "day"]);
        var today = DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, HostingService.JordanTime));
        var packages = await db.AgencyPackages.AsNoTracking().Where(row => row.AgencyId == owner && row.StartDate >= today)
            .Select(row => new { row.PackageId, row.Title, row.TitleArabic, row.StartDate, row.EndDate, row.PriceMinor, row.CurrencyCode }).ToListAsync(ct);
        var best = packages.Select(row => (Row: row, Score: Words(row.Title + " " + row.TitleArabic).Intersect(wanted).Count()))
            .OrderByDescending(row => row.Score).ThenBy(row => row.Row.StartDate).FirstOrDefault();
        if (best.Score < 2) return null;
        var days = await db.PackageDays.AsNoTracking().Where(row => row.PackageId == best.Row.PackageId).OrderBy(row => row.DayNumber).ToListAsync(ct);
        if (days.Count == 0) return null;
        var culture = CultureInfo.GetCultureInfo(arabic ? "ar-JO" : "en-GB");
        var title = arabic ? best.Row.TitleArabic ?? best.Row.Title : best.Row.Title;
        var lines = days.Select(day => arabic
            ? $"اليوم {day.DayNumber}: {day.TitleArabic ?? day.Title}\n{day.DetailsArabic ?? day.Details}"
            : $"Day {day.DayNumber}: {day.Title}\n{day.Details}");
        return (arabic ? $"أقرب باقة عندك لطلبك هي «{title}»، من {best.Row.StartDate?.ToString("d MMMM", culture)} لـ {best.Row.EndDate?.ToString("d MMMM yyyy", culture)}، بسعر {best.Row.PriceMinor / 1000m:0.###} د.أ. للشخص.\n"
            : $"Your closest package is “{title}”, {best.Row.StartDate?.ToString("d MMMM", culture)} to {best.Row.EndDate?.ToString("d MMMM yyyy", culture)}, {best.Row.PriceMinor / 1000m:0.###} {best.Row.CurrencyCode} per person.\n")
            + string.Join('\n', lines);
    }

    /// <summary>The first line of a summary: what needs this person now.</summary>
    internal async Task<string> Waiting(string role, Guid owner, bool arabic, CancellationToken ct)
    {
        var now = DateTime.UtcNow;
        var open = db.Bookings.AsNoTracking().Where(row => row.Status == "PendingPayment" && row.PaymentExpiresUtc > now);
        var items = new List<string>();
        void Add(int count, string english, string translated) { if (count > 0) items.Add($"• {(arabic ? translated : english)}: {count}"); }
        if (role == "Traveler")
            Add(await open.CountAsync(row => row.TravelerId == owner && (
                !db.AgreementSignatures.Any(sign => sign.AgreementKind == "booking" && sign.AgreementId == row.BookingId && sign.SignerId == owner) ||
                db.AgreementSignatures.Count(sign => sign.AgreementKind == "booking" && sign.AgreementId == row.BookingId) >= 2), ct), "Bookings to sign or pay", "حجوزات بدها توقيع أو دفع");
        if (role is "Supplier" or "Agency")
            Add(await open.CountAsync(row => row.PartnerId == owner && !db.AgreementSignatures.Any(sign =>
                sign.AgreementKind == "booking" && sign.AgreementId == row.BookingId && sign.SignerId == owner), ct), "Bookings to sign", "حجوزات بانتظار توقيعك");
        if (role == "Supplier")
            Add(await db.CoordinationRequests.CountAsync(row => row.SupplierId == owner && (row.Status == "Pending" || row.Status == "NeedsDetails"), ct), "Agency requests to price", "طلبات مكاتب بانتظار سعرك");
        if (role == "Agency")
            Add(await db.CoordinationRequests.CountAsync(row => row.AgencyId == owner && row.Status == "Quoted", ct), "Supplier prices to review", "أسعار مزوّدين بانتظار موافقتك");
        var jordanNow = TimeZoneInfo.ConvertTimeFromUtc(now, HostingService.JordanTime);
        if (role is "Supplier" or "Agency")
            Add(await db.CoordinationRequests.CountAsync(row => (row.SupplierId == owner || row.AgencyId == owner) && row.Status == "Confirmed" && row.ActivityLocalTime > jordanNow &&
                !db.AgreementSignatures.Any(sign => sign.AgreementKind == "activity" && sign.AgreementId == row.RequestId && sign.SignerId == owner), ct), "Activity agreements to sign", "اتفاقيات أنشطة بانتظار توقيعك");
        if (role is "Supplier" or "Host")
            Add(await HostAnswers.Unsigned(db, owner).CountAsync(ct), "Hosting agreements to sign", "اتفاقيات استضافة بانتظار توقيعك");
        if (role == "Host")
            Add(await db.HostingRequests.CountAsync(row => row.HostId == owner && row.Status == "Pending" && row.StartsUtc > now, ct), "Requests to answer", "طلبات بانتظار ردّك");
        if (role == "Admin")
        {
            Add(await db.AccountReviews.CountAsync(row => row.Status == "Pending", ct), "Applications to review", "طلبات تسجيل بانتظار قرارك");
            Add(await db.BookingRefunds.CountAsync(row => row.Status == "Requested", ct), "Refunds to decide", "طلبات استرداد بانتظار قرارك");
        }
        return items.Count == 0 ? arabic ? "أمورك تمام، ما في إشي بانتظارك هسا." : "All clear, nothing is waiting for you now."
            : (arabic ? "بانتظارك هسا:\n" : "Waiting for you now:\n") + string.Join('\n', items);
    }

    private static bool Has(string text, params string[] words) => words.Any(word => text.Contains(Normalize(word), StringComparison.Ordinal));

    internal static string Normalize(string value) => Catalog.SearchText.Normalize(value);
}
