using System.Globalization;
using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using Roamly.Web.Data;
using Roamly.Web.Services.Catalog;
using Roamly.Web.Services.Itineraries;

namespace Roamly.Web.Services.AI;

/// <summary>
/// Answers worked out from the database: what waits for this account, fees, prices, seats, offers by place or budget and
/// ready texts built from the account's own offers. Every number and date is read, never written by the model.
/// </summary>
public sealed partial class LiveAnswers(RoamlyDbContext db, SupplierCatalogService catalog, RoleAnswers records)
{
    private const short CookingBranch = 21;

    private sealed record Offer(Guid Id, string Title, string About, string Place, int PlaceId, decimal Price, string Currency,
        bool PerPerson, bool Cooking, int? Seats, DateOnly? Start, string Status, bool HasPhoto);

    public async Task<string?> Find(string role, Guid owner, string question, bool arabic, CancellationToken ct)
    {
        var q = RoleAnswers.Normalize(question);
        bool Has(params string[] words) => words.Any(word => q.Contains(RoleAnswers.Normalize(word), StringComparison.Ordinal));
        string T(string english, string translated) => arabic ? translated : english;
        var writes = Has("write", "draft", "describe", "اكتب", "صيغ", "اوصف");

        if (Has("what do i need to do", "what should i do", "waiting for me", "what is waiting", "شو لازم اعمل", "شو المطلوب مني", "شو بانتظاري", "شو لازم اسوي"))
            return role == "Guest" ? T("Sign in to see what is waiting for you.", "سجّل الدخول عشان أعرض شو بانتظارك.") : await records.Waiting(role, owner, arabic, ct);

        if (role is "Supplier" or "Agency" or "Admin" or "Guest" &&
            Has("registration fee", "subscription cost", "subscription price", "how much is", "how much does the subscription", "رسوم التسجيل", "سعر الاشتراك", "قديش اشتراك", "قديش الاشتراك", "كم الاشتراك") &&
            Has("subscription", "registration", "plan", "اشتراك", "التسجيل"))
        {
            var audience = role is "Supplier" or "Agency" ? role : Has("agency", "مكتب") ? "Agency" : "Supplier";
            var plans = await db.Plans.AsNoTracking().Where(row => row.AudienceRole == audience && row.IsActive && (row.IsRegistration || row.PeriodMonths != null))
                .OrderByDescending(row => row.IsRegistration).ThenBy(row => row.PeriodMonths)
                .Select(row => new { row.IsRegistration, row.PeriodMonths, row.PriceMinor, row.CurrencyCode, Digits = row.CurrencyCodeNavigation.MinorUnitDigits }).ToListAsync(ct);
            var lines = plans.Select(row => "- " + (row.IsRegistration ? T("Registration fee, paid once", "رسوم التسجيل، مرة وحدة")
                : row.PeriodMonths == 1 ? T("Monthly plan", "اشتراك شهري") : T("Annual plan", "اشتراك سنوي")) + $": {row.PriceMinor / (decimal)Math.Pow(10, row.Digits):0.##} {row.CurrencyCode}");
            var who = audience == "Agency" ? T("a travel agency", "لمكتب السياحة") : T("a supplier", "للمزوّد");
            return T($"For {who}:\n", $"الرسوم {who}:\n") + string.Join('\n', lines) +
                T("\nTravelers and local hosts pay no subscription.", "\nالمسافر والمضيفة ما بيدفعوا أي اشتراك.");
        }

        if (role is "Supplier" or "Agency" && Has("sell", "price it at", "بعت", "ببيع", "بيعت") && Amount().Match(Digits(q)) is { Success: true } asked &&
            decimal.TryParse(asked.Value, NumberStyles.Number, CultureInfo.InvariantCulture, out var sale) && sale > 0)
            return T($"On {sale:0.###} JOD you receive {sale * .8m:0.###} JOD, and Roamly keeps {sale * .2m:0.###} JOD (20%).",
                $"من {sale:0.###} د.أ. بيوصلك {sale * .8m:0.###} د.أ.، وروملي بتاخذ {sale * .2m:0.###} د.أ. (20%).");

        if (role is "Supplier" or "Agency" && Has("subscription", "my plan", "اشتراك") && Has("end", "expire", "until", "active", "بخلص", "ينتهي", "بينتهي", "لغايه", "فعال"))
        {
            var until = await db.PlanPurchases.AsNoTracking().Where(row => row.AccountId == owner && row.Status == "Paid" && row.ChargeKind == "Subscription" && row.EndsUtc > DateTime.UtcNow)
                .MaxAsync(row => row.EndsUtc, ct);
            return until is DateTime end
                ? T($"Your plan is active until {Day(DateOnly.FromDateTime(end), arabic)}. You can renew early from Manage subscription, and the new period starts after this one.",
                    $"اشتراكك فعّال لغاية {Day(DateOnly.FromDateTime(end), arabic)}. وبتقدر تجدّده بدري من «إدارة الاشتراك»، والمدة الجديدة بتبلّش بعد هاي.")
                : T("You have no active plan now. Choose a monthly or annual plan in Manage subscription.", "ما عندك اشتراك فعّال هسا. اختار شهري أو سنوي من «إدارة الاشتراك».");
        }

        if (role is "Supplier" or "Agency" && !writes && Has("did i earn", "have i earned", "my earnings", "my revenue", "my income", "كسبت", "ارباحي", "دخلي", "وصلني"))
        {
            var rows = await db.BookingPayouts.AsNoTracking().Where(row => row.BeneficiaryId == owner && row.CurrencyCode == "JOD")
                .Select(row => new { row.AmountMinor, row.Status }).ToListAsync(ct);
            var done = rows.Where(row => row.Status == "Settled").ToList();
            var waiting = rows.Where(row => row.Status == "Pending").Sum(row => row.AmountMinor);
            return done.Count == 0 && waiting == 0
                ? T("You have no transfers yet. Your 80% is recorded as soon as a traveler pays for a booking.", "لسه ما وصلك أي تحويل. حصتك 80% بتتسجّل أول ما المسافر يدفع ثمن حجز.")
                : T($"You have received {done.Sum(row => row.AmountMinor) / 1000m:0.###} JOD (transfers: {done.Count}).", $"وصلك {done.Sum(row => row.AmountMinor) / 1000m:0.###} د.أ. (عدد التحويلات: {done.Count}).") +
                    (waiting > 0 ? T($"\nStill on the way: {waiting / 1000m:0.###} JOD.", $"\nولسه بالطريق: {waiting / 1000m:0.###} د.أ.") : "") +
                    T("\nEvery transfer is listed in Billing and receipts.", "\nكل تحويل بتلاقيه بـ«الفواتير والإيصالات».");
        }

        if (role == "Admin")
        {
            if (Has("commission", "عمول") && !writes)
            {
                var rows = await db.Bookings.AsNoTracking().Where(row => row.CommissionMinor > 0 && row.Status == "Confirmed" && row.PaymentShares.Any(share => share.PaidUtc != null))
                    .Select(row => row.CommissionMinor!.Value).ToListAsync(ct);
                return T($"Roamly's commission so far is {rows.Sum() / 1000m:0.###} JOD, which is 20% of the paid and confirmed bookings ({rows.Count}).",
                    $"عمولة روملي لحد هسا {rows.Sum() / 1000m:0.###} د.أ.، وهي 20% من الحجوزات المدفوعة والمؤكدة (عددها {rows.Count}).");
            }
            if (Has("how many", "كم", "قديش") && Has("account", "user", "حساب", "مستخدم"))
            {
                var totals = await db.Accounts.AsNoTracking().GroupBy(row => row.RoleCode).Select(group => new { group.Key, Count = group.Count() }).ToListAsync(ct);
                string Name(string code) => code switch { "Traveler" => T("Travelers", "مسافرين"), "Supplier" => T("Suppliers", "مزوّدين"), "Agency" => T("Travel agencies", "مكاتب سياحة"), "Host" => T("Local hosts", "مضيفات"), _ => T("Admins", "مشرفين") };
                return T($"There are {totals.Sum(row => row.Count)} accounts:\n", $"في {totals.Sum(row => row.Count)} حسابات:\n") + string.Join('\n', totals.Select(row => $"- {Name(row.Key)}: {row.Count}"));
            }
            if (Has("how many", "كم", "قديش") && Has("package", "service", "باق", "خدم"))
            {
                var services = await db.SupplierServices.CountAsync(row => row.Status == "Published", ct);
                var packages = await db.AgencyPackages.CountAsync(row => row.Status == "Published", ct);
                return T($"Published now:\n- Services: {services}\n- Packages: {packages}", $"المنشور هلأ:\n- الخدمات: {services}\n- الباقات: {packages}");
            }
            return null;
        }

        if (role is "Supplier" or "Agency") return await Own(role, owner, question, q, arabic, ct);
        if (role is "Traveler" or "Guest") return await Public(question, q, arabic, ct);
        return null;
    }

    // Questions and texts about the partner's own services or packages.
    private async Task<string?> Own(string role, Guid owner, string question, string q, bool arabic, CancellationToken ct)
    {
        bool Has(params string[] words) => words.Any(word => q.Contains(RoleAnswers.Normalize(word), StringComparison.Ordinal));
        string T(string english, string translated) => arabic ? translated : english;
        var service = role == "Supplier";
        var describe = Has("write", "draft", "describe", "اكتب", "صيغ", "اوصف") && Has("description", "وصف", "نص", "offer text", "announcement", "اعلان", "منشور");
        var improve = Has("improve", "more bookings", "احسن", "تزيد", "زياده الحجوزات");
        var priceHelp = Has("price a", "how to price", "help me price", "اسعر", "تسعير");
        var cheap = Has("cheapest", "lowest price", "ارخص", "اقل سعر");
        var dear = Has("most expensive", "highest price", "اغلي", "اعلي سعر");
        var first = Has("starts first", "next package", "first package", "اول باقه", "اقرب باقه", "تبدا اول");
        var seats = Has("most seats", "seats left", "اكثر مقاعد", "المقاعد الفاضيه", "المقاعد المتبقيه", "ضايل فيها");
        var count = Has("how many", "كم", "قديش") && Has("service", "package", "خدم", "باق") && JordanStops.NamedIn(question).Any();
        if (!(describe || improve || priceHelp || cheap || dear || first || seats || count)) return null;

        var offers = await Mine(service, owner, arabic, ct);
        var noun = service ? T("service", "خدمة") : T("package", "باقة");
        if (offers.Count == 0) return T($"You have no {noun} yet.", $"لسه ما عندك أي {noun}.");
        var places = await PlacesIn(JordanStops.NamedIn(question), ct);
        var here = places.Count == 0 ? offers : offers.Where(row => places.Contains(row.PlaceId)).ToList();

        if (describe)
        {
            var best = Closest(offers, question) ?? here.OrderByDescending(row => row.Status == "Published").ThenBy(row => row.Start).FirstOrDefault();
            if (best is null) return null;
            var price = Money(best.Price, best.Currency, arabic) + " " + (best.PerPerson ? T("per person", "للشخص") : T("for the group", "للمجموعة"));
            var days = service ? [] : await db.PackageDays.AsNoTracking().Where(row => row.PackageId == best.Id).OrderBy(row => row.DayNumber)
                .Select(row => arabic ? row.TitleArabic ?? row.Title : row.Title).ToListAsync(ct);
            return T("Here is a text ready to use:\n", "هاد نص جاهز للاستعمال:\n") + $"{best.Title}\n{best.About.Trim()}\n" +
                (days.Count > 1 ? string.Join('\n', days.Select((day, i) => $"- {T("Day", "اليوم")} {i + 1}: {day}")) + "\n" : "") +
                $"- {T("Where", "المكان")}: {best.Place}\n- {T("Price", "السعر")}: {price}\n" +
                (best.Seats is int size ? $"- {(service ? T("Group of up to", "المجموعة لحد") : T("Seats", "المقاعد"))}: {size}\n" : "") +
                (best.Start is DateOnly start ? $"- {T("Date", "التاريخ")}: {Day(start, arabic)}\n" : "") +
                T("Book it now on Roamly.", "احجزها هلأ على روملي.");
        }

        if (improve)
        {
            var tips = new List<string>();
            var noPhoto = offers.Count(row => !row.HasPhoto);
            if (noPhoto > 0) tips.Add(T($"Add a clear photo or short video to {noPhoto} of them; travelers choose with their eyes first.", $"أضف صورة واضحة أو فيديو قصير لـ {noPhoto} منها، لأنه المسافر بيختار بعينه أول."));
            var shortText = offers.Where(row => row.About.Length < 80).ToList();
            if (shortText.Count > 0) tips.Add(T($"Lengthen {shortText.Count} short descriptions, for example “{shortText[0].Title}”: say what the guest does, how long it takes and what is included.", $"طوّل {shortText.Count} وصف قصير، مثل «{shortText[0].Title}»: احكي شو بيعمل الضيف وقديش المدة وشو المشمول."));
            var drafts = offers.Count(row => row.Status == "Draft");
            if (drafts > 0) tips.Add(T($"Publish your drafts ({drafts}) when they are ready; a draft is seen only by you.", $"انشر المسودات ({drafts}) لما تجهز، لأنه المسودة ما بيشوفها غيرك."));
            tips.Add(T("Answer messages and sign new bookings quickly; a booking expires if it is not signed within 24 hours.", "رد على الرسائل ووقّع الحجوزات بسرعة، لأنه الحجز بينتهي إذا ما توقّع خلال 24 ساعة."));
            tips.Add(T("Offer a few prices, so there is a choice for a small budget too.", "نوّع بالأسعار عشان يكون في خيار لصاحب الميزانية الصغيرة كمان."));
            return T("Here is what will help most, from your own offers:\n", "هاد اللي بيفيدك أكثر، حسب عروضك:\n") + string.Join('\n', tips.Take(4).Select((tip, i) => $"{i + 1}. {tip}"));
        }

        if (priceHelp)
        {
            var near = here.Count > 0 && places.Count > 0 ? here : offers;
            return T($"Your own {noun}s{(places.Count > 0 && here.Count > 0 ? " in this area" : "")} are priced from {near.Min(row => row.Price):0.###} to {near.Max(row => row.Price):0.###} JOD.\n",
                    $"أسعارك{(places.Count > 0 && here.Count > 0 ? " بهالمنطقة" : "")} من {near.Min(row => row.Price):0.###} لـ {near.Max(row => row.Price):0.###} د.أ.\n") +
                T("To set a price:\n1. Add up your cost for one guest: food, staff, transport and the host's fee if there is one.\n2. Add your profit.\n3. Divide by 0.8, so Roamly's 20% does not come out of your profit.\nExample: a cost and profit of 24 JOD means a price of 30 JOD.",
                    "عشان تحط السعر:\n1. اجمع كلفة الضيف الواحد: الأكل والشغل والنقل وأجر المضيفة إذا في.\n2. زيد ربحك.\n3. قسّم على 0.8، عشان نسبة روملي 20% ما تنخصم من ربحك.\nمثال: إذا الكلفة مع الربح 24 دينار، السعر 30 دينار.");
        }

        if (count)
            return T($"You have {here.Count} {noun}{(here.Count == 1 ? "" : "s")} there:\n", $"عندك هناك {here.Count}:\n") + Lines(here.Take(8), arabic);

        if (here.Count == 0) return null;
        if (seats)
        {
            var room = await SeatAvailability.Packages(db, here.Where(row => row.Status == "Published").Select(row => row.Id).ToArray(), null, ct);
            var open = here.Where(row => row.Status == "Published" && row.Start is not null && (!room.TryGetValue(row.Id, out var left) || !left.Full))
                .OrderByDescending(row => row.Seats).Take(5).ToList();
            if (service || open.Count == 0) return null;
            return T("Your packages with the most seats available:\n", "باقاتك اللي فيها أكثر مقاعد متاحة:\n") + string.Join('\n', open.Select(row =>
                $"- {row.Title}، {Day(row.Start!.Value, arabic)}: {(room.TryGetValue(row.Id, out var left) ? T(left.English, left.Arabic) : row.Seats?.ToString())}".Replace("،", arabic ? "،" : ",")));
        }
        if (first)
        {
            var today = DateOnly.FromDateTime(DateTime.UtcNow.AddHours(3));
            var next = here.Where(row => row.Start >= today).OrderBy(row => row.Start).Take(3).ToList();
            return next.Count == 0 ? T("You have no coming package.", "ما عندك باقة قادمة.") : T("Your next packages:\n", "أقرب باقاتك:\n") + Lines(next, arabic);
        }
        var sorted = (dear ? here.OrderByDescending(row => row.Price) : here.OrderBy(row => row.Price)).Take(3).ToList();
        return (dear ? T($"Your most expensive {noun}s:\n", service ? "أغلى خدماتك:\n" : "أغلى باقاتك:\n")
            : T($"Your cheapest {noun}s:\n", service ? "أرخص خدماتك:\n" : "أرخص باقاتك:\n")) + Lines(sorted, arabic);
    }

    // What travelers and visitors ask about offers and places.
    private async Task<string?> Public(string question, string q, bool arabic, CancellationToken ct)
    {
        bool Has(params string[] words) => words.Any(word => q.Contains(RoleAnswers.Normalize(word), StringComparison.Ordinal));
        string T(string english, string translated) => arabic ? translated : english;
        // A short post about a place, ready to share.
        if (Has("write", "اكتب", "صيغ") && Has("post", "caption", "منشور", "بوست") && JordanStops.NamedIn(question) is [var one, ..])
        {
            var spot = JordanStops.FindArea(one)!;
            var best = JordanStops.All.Where(stop => stop.Area == one).OrderByDescending(stop => stop.Priority).Take(2).ToList();
            return T($"A post ready to share:\n{spot.English} stays with you.\nFrom {best[0].English} to {best[^1].English}, every corner has its own story.\nIf you are planning a trip to Jordan, give it a whole day.\n#Jordan #Roamly",
                $"منشور جاهز:\n{spot.Arabic} بتضل بالبال.\nمن {best[0].Arabic} لـ {best[^1].Arabic}، كل زاوية إلها حكاية.\nإذا ناوي تزور الأردن، خصّصلها يوم كامل.\n#الأردن #روملي");
        }
        // "My bookings", "how do I book" and change requests belong to other answers.
        if (Has("my booking", "my trips", "حجوزاتي", "رحلاتي", "how do i", "how can i", "كيف", "refund", "استرد", "change", "تعديل", "اعدل")) return null;
        var named = JordanStops.NamedIn(question);
        var about = Has("experience", "service", "offer", "package", "activit", "تجارب", "تجربه", "خدمات", "خدمه", "عرض", "عروض", "باق", "بكج", "نشاط", "انشطه");
        var cheap = Has("cheapest", "lowest price", "ارخص", "اقل سعر");
        var cooking = Has("cooking", "cook ", "طبخ");
        var budget = Has("jod", "dinar", "دينار", "دنانير", "budget", "ميزاني") && Amount().Match(Digits(q)) is { Success: true } found &&
            decimal.TryParse(found.Value, NumberStyles.Number, CultureInfo.InvariantCulture, out var most) ? most : (decimal?)null;

        if (cheap || cooking || budget is not null || (about && named.Length > 0))
        {
            var packagesOnly = Has("package", "باق", "بكج");
            var places = await PlacesIn(named, ct);
            var all = (await Open(arabic, ct)).Where(row => (!packagesOnly || row.Start is not null) && (!cooking || row.Cooking)).OrderBy(row => row.Price).ToList();
            var here = all.Where(row => (places.Count == 0 || places.Contains(row.PlaceId)) && (budget is null || row.Price <= budget)).ToList();
            var area = string.Join(T(" and ", " و"), named.Select(id => JordanStops.FindArea(id)!).Select(row => T(row.English, row.Arabic)));
            var where = named.Length == 0 ? "" : T($" in {area}", $" في {area}");
            var under = budget is null ? "" : T($" up to {budget:0.###} JOD", $" لحد {budget:0.###} د.أ.");
            if (here.Count == 0)
                return T($"There is nothing open{where}{under} right now.", $"ما في إشي متاح{where}{under} هسا.") +
                    (all.Count == 0 ? "" : T(" These are the lowest prices elsewhere:\n", " وهاي أقل الأسعار بأماكن ثانية:\n") + Lines(all.Take(4), arabic));
            var intro = cheap ? T($"The lowest prices{where}:", $"أقل الأسعار{where}:") : cooking ? T($"Cooking experiences{where}{under}:", $"تجارب الطبخ{where}{under}:")
                : T($"Open now{where}{under}:", $"المتاح هلأ{where}{under}:");
            return intro + "\n" + Lines(here.Take(6), arabic) + (here.Count > 6 ? T($"\nand {here.Count - 6} more in Services and packages.", $"\nوكمان {here.Count - 6} بـ«الخدمات والباقات».") : "");
        }

        if (named.Length != 1) return null;
        var place = JordanStops.FindArea(named[0])!;
        var stops = JordanStops.All.Where(stop => stop.Area == place.Id).ToList();
        // One day in an area: the best-known stops, in the order of the day.
        if (Has("suggest", "plan", "a day", "one day", "اقترح", "خطط", "رتب", "يوم") && !Has("days", "ايام", "يومين"))
        {
            var easy = Has("kid", "child", "family", "اولاد", "اطفال", "عيله", "ختيار", "كبير");
            var day = stops.Where(stop => !easy || !stop.Demanding && !stop.Water).OrderByDescending(stop => stop.Priority).Take(3)
                .OrderBy(stop => "MDAE".IndexOf(stop.Times[0])).ToList();
            string When(char part) => part switch { 'M' => T("Morning", "الصبح"), 'D' => T("Midday", "الظهر"), 'A' => T("Afternoon", "العصر"), _ => T("Evening", "المسا") };
            return T($"A day in {place.English}{(easy ? " with the family" : "")}:\n", $"يوم في {place.Arabic}{(easy ? " مع العيلة" : "")}:\n") +
                string.Join('\n', day.Select(stop => $"- {When(stop.Times[0])}: {T(stop.English, stop.Arabic)}. {T(stop.Details, stop.DetailsArabic)}")) +
                T("\nFor your own dates, open Plan my trip.", "\nولتواريخك إنت، افتح «خطّط رحلتي».");
        }
        if (!about && Has("see", "visit", "about", "tell me", "what is", "do in", "اشوف", "ازور", "زياره", "احكيلي", "معلومات", "شو في", "ايش في", "شو اعمل"))
            return T($"In {place.English} you can see:\n", $"في {place.Arabic} بتقدر تشوف:\n") +
                string.Join('\n', stops.OrderByDescending(stop => stop.Priority).Take(4).Select(stop => $"- {T(stop.English, stop.Arabic)}: {T(stop.Details, stop.DetailsArabic)}"));
        return null;
    }

    private async Task<List<Offer>> Mine(bool service, Guid owner, bool arabic, CancellationToken ct) => service
        ? await db.SupplierServices.AsNoTracking().Where(row => row.SupplierId == owner).Select(row => new Offer(row.ServiceId,
            arabic ? row.TitleArabic ?? row.Title : row.Title, arabic ? row.DescriptionArabic ?? row.Description : row.Description,
            arabic ? row.Place.ArabicName : row.Place.EnglishName, row.PlaceId, row.PriceMinor / 1000m, row.CurrencyCode,
            row.PricingUnit == "Person", row.BranchId == CookingBranch, row.Capacity, null, row.Status, row.OfferMedia.Any())).ToListAsync(ct)
        : await db.AgencyPackages.AsNoTracking().Where(row => row.AgencyId == owner).Select(row => new Offer(row.PackageId,
            arabic ? row.TitleArabic ?? row.Title : row.Title, arabic ? row.DescriptionArabic ?? row.Description : row.Description,
            arabic ? row.Place.ArabicName : row.Place.EnglishName, row.PlaceId, row.PriceMinor / 1000m, row.CurrencyCode,
            true, false, row.Capacity, row.StartDate, row.Status, row.OfferMedia.Any())).ToListAsync(ct);

    // Everything a traveler can book now; sold-out offers are left out.
    private async Task<List<Offer>> Open(bool arabic, CancellationToken ct)
    {
        var full = await SeatAvailability.FullOffers(db, ct);
        var services = (await catalog.PublicAsync(ct)).Where(row => row.PriceMinor > 0 && !full.Contains(row.Id)).Select(row => new Offer(row.Id,
            arabic ? row.TitleArabic ?? row.Title : row.Title, "", arabic ? row.ArabicPlace : row.Place, row.PlaceId,
            row.PriceMinor / 1000m, row.Currency, row.PricingUnit == "Person", row.BranchId == CookingBranch, row.Capacity, null, row.Status, true));
        var packages = await AgencyPackageAvailability.Published(db, DateTime.UtcNow).Where(row => !full.Contains(row.PackageId))
            .Select(row => new Offer(row.PackageId, arabic ? row.TitleArabic ?? row.Title : row.Title, "",
                arabic ? row.Place.ArabicName : row.Place.EnglishName, row.PlaceId, row.PriceMinor / 1000m, row.CurrencyCode,
                true, false, row.Capacity, row.StartDate, row.Status, true)).ToListAsync(ct);
        return services.Concat(packages).ToList();
    }

    private async Task<HashSet<int>> PlacesIn(string[] areas, CancellationToken ct) => areas.Length == 0 ? []
        : (await db.Places.AsNoTracking().Select(row => new { row.PlaceId, row.EnglishName, row.Governorate }).ToListAsync(ct))
            .Where(row => JordanStops.AreaOf(row.EnglishName, row.Governorate) is { } area && areas.Contains(area.Id)).Select(row => row.PlaceId).ToHashSet();

    // The offer whose title shares the most words with the question.
    private static Offer? Closest(List<Offer> offers, string question)
    {
        static HashSet<string> Words(string text) => RoleAnswers.Normalize(text).Split([' ', ':', ',', '،', '-', '.', '?', '؟', '&'], StringSplitOptions.RemoveEmptyEntries)
            .Select(word => word.Length > 4 && word[0] is 'ب' or 'و' ? word[1..] : word)
            .Select(word => word.StartsWith("ال", StringComparison.Ordinal) ? word[2..] : word).Where(word => word.Length > 2).ToHashSet();
        var wanted = Words(question);
        wanted.ExceptWith(["announcement", "new", "اعلان", "منشور", "جديده", "write", "description", "for", "the", "package", "service", "experience", "attractive", "وصف", "جذاب", "تجربه", "باقه", "خدمه", "عندي", "اكتب", "لباقه", "لتجربه", "لخدمه"]);
        var best = offers.Select(row => (Row: row, Score: Words(row.Title).Intersect(wanted).Count() + (wanted.Overlaps(Words(row.Place)) ? 1 : 0)))
            .OrderByDescending(row => row.Score).ThenBy(row => row.Row.Start).FirstOrDefault();
        return best.Score > 0 ? best.Row : null;
    }

    private static string Lines(IEnumerable<Offer> offers, bool arabic) => string.Join('\n', offers.Select(row =>
        $"- {row.Title}: {Money(row.Price, row.Currency, arabic)} " +
        (row.PerPerson ? arabic ? "للشخص" : "per person" : arabic ? "للمجموعة" : "per group") +
        (row.Start is DateOnly start ? (arabic ? "، " : ", ") + Day(start, arabic) : "")));

    private static string Money(decimal value, string currency, bool arabic) =>
        value.ToString("0.###", CultureInfo.InvariantCulture) + " " + (arabic && currency == "JOD" ? "د.أ." : currency);

    private static string Day(DateOnly date, bool arabic) => date.ToString("d MMMM yyyy", CultureInfo.GetCultureInfo(arabic ? "ar-JO" : "en-GB"));

    private static string Digits(string text) => string.Concat(text.Select(ch => ch is >= '٠' and <= '٩' ? (char)('0' + (ch - '٠')) : ch));

    [GeneratedRegex(@"\d+(\.\d+)?")]
    private static partial Regex Amount();
}
