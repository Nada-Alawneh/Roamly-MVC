using System.Globalization;
using Microsoft.EntityFrameworkCore;
using Roamly.Web.Data;
using Roamly.Web.Services.Hosting;

namespace Roamly.Web.Services.AI;

/// <summary>Short spoken-style answers for a local host, read from her own requests. Amounts and dates never come from the language model.</summary>
public sealed class HostAnswers(RoamlyDbContext db)
{
    public async Task<string?> Find(Guid host, string question, bool arabic, CancellationToken ct)
    {
        var q = question.ToLowerInvariant().Replace('أ', 'ا').Replace('إ', 'ا').Replace('آ', 'ا').Replace('ة', 'ه').Replace('ى', 'ي');
        bool Has(params string[] words) => words.Any(word => q.Contains(word, StringComparison.Ordinal));
        if (Has("draft", "write", "اكتب", "صيغ")) return null;
        if (Has("how do i answer", "how do i accept", "how do i reply", "كيف بجاوب", "كيف اوافق", "كيف بوافق", "كيف ارد", "كيف برد"))
            return arabic
                ? "١. افتحي «طلباتي».\n٢. افتحي الطلب وشوفي الأكلة والموعد وعدد الضيوف وأجرك.\n٣. إذا مناسب إلك اضغطي «نعم، موافقة».\n٤. إذا مش مناسب اضغطي «لا، ما بقدر هالمرة» واختاري السبب.\n٥. إذا عندك سؤال اكتبيه تحت بالشات."
                : "1. Open My requests.\n2. Open the request to see the dish, date, guests and your fee.\n3. If it suits you, press “Yes, I accept”.\n4. If not, press “No, I cannot this time” and choose the reason.\n5. If you have a question, write it in the chat below.";
        var topic = Has("next guest", "coming", "when", "ضيوفي", "الجاي", "القادم", "متي") ? "next"
            : Has("earn", "fee", "money", "paid", "transfer", "ربح", "كسبت", "مستحق", "فلوس", "اجري", "دخلي", "تحويل") ? "money"
            : Has("new", "summary", "request", "جديد", "طلب", "ملخص", "شو عندي") ? "new" : null;
        if (topic is null) return null;

        var now = DateTime.UtcNow;
        var requests = db.HostingRequests.AsNoTracking().Where(row => row.HostId == host);
        if (topic == "money")
        {
            var agreed = await requests.Where(row => row.Status == "Accepted" && row.CurrencyCode == "JOD").Select(row => row.FeeMinor).ToListAsync(ct);
            var received = await db.BookingPayouts.AsNoTracking().Where(row => row.BeneficiaryId == host && row.Status == "Settled" && row.CurrencyCode == "JOD")
                .SumAsync(row => (long?)row.AmountMinor, ct) ?? 0;
            if (agreed.Count == 0) return arabic ? "لسه ما وافقتي على طلبات. أول ما توافقي على طلب بيظهر أجرك هون." : "You have not accepted a request yet. Your fee appears here as soon as you accept one.";
            return arabic
                ? $"اتفقتي على {Jod(agreed.Sum())} دينار من {(agreed.Count == 1 ? "طلب واحد" : $"{agreed.Count} طلبات")}.\nاللي وصلك لحد هسا: {Jod(received)} دينار."
                : $"You agreed on {Jod(agreed.Sum())} JOD from {agreed.Count} {(agreed.Count == 1 ? "request" : "requests")}.\nReceived so far: {Jod(received)} JOD.";
        }

        var status = topic == "new" ? "Pending" : "Accepted";
        var rows = await requests.Where(row => row.Status == status && row.StartsUtc > now).OrderBy(row => row.StartsUtc)
            .Select(row => new { row.Dish, row.StartsUtc, row.PartySize, row.FeeMinor }).ToListAsync(ct);
        // An accepted request still needs her signature, so "anything new?" says it too.
        var toSign = topic == "new" ? await Unsigned(db, host).CountAsync(ct) : 0;
        var sign = toSign == 0 ? "" : arabic
            ? toSign == 1 ? "ضايل عليكي توقيع اتفاقية وحدة. افتحي «طلباتي» ووقّعيها." : $"ضايل عليكي توقيع {toSign} اتفاقيات. افتحي «طلباتي» ووقّعيهم."
            : $"Agreements waiting for your signature: {toSign}. Open My requests to sign.";
        if (rows.Count == 0 && toSign > 0) return (arabic ? "ما في طلبات جديدة هسا.\n" : "There are no new requests now.\n") + sign;
        if (rows.Count == 0)
            return topic == "new"
                ? arabic ? "ما في طلبات جديدة هسا. بنخبرك أول ما يوصلك طلب." : "There are no new requests now. We will tell you as soon as one arrives."
                : arabic ? "ما في ضيوف قادمين هسا." : "You have no coming guests now.";
        var title = topic == "new"
            ? arabic ? rows.Count == 1 ? "عندك طلب جديد بانتظار ردّك:" : $"طلبات بانتظار ردّك: {rows.Count}" : rows.Count == 1 ? "One new request is waiting for your answer:" : $"{rows.Count} new requests are waiting for your answer:"
            : arabic ? "ضيوفك القادمين:" : "Your next guests:";
        var culture = CultureInfo.GetCultureInfo(arabic ? "ar-JO" : "en-US");
        return title + "\n" + string.Join('\n', rows.Take(5).Select(row =>
        {
            var local = TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(row.StartsUtc, DateTimeKind.Utc), HostingService.JordanTime);
            var dish = arabic ? HostDetails.Find(row.Dish)?.Arabic ?? row.Dish : row.Dish;
            var when = local.ToString("dddd d MMMM", culture) + (arabic ? " الساعة " : " at ") + local.ToString("HH:mm", CultureInfo.InvariantCulture);
            return arabic ? $"• {dish}، {when}، عدد الضيوف {row.PartySize}، أجرك {Jod(row.FeeMinor)} دينار" : $"• {dish}, {when}, {row.PartySize} guests, your fee is {Jod(row.FeeMinor)} JOD";
        })) + (toSign > 0 ? "\n" + sign : "");
    }

    /// <summary>Accepted hosting requests with a coming date that this supplier or host has not signed yet.</summary>
    internal static IQueryable<Data.Entities.HostingRequest> Unsigned(RoamlyDbContext db, Guid account) =>
        db.HostingRequests.AsNoTracking().Where(row => (row.HostId == account || row.SupplierId == account) && row.Status == "Accepted" && row.StartsUtc > DateTime.UtcNow &&
            !db.AgreementSignatures.Any(sign => sign.AgreementKind == "hosting" && sign.AgreementId == row.Id && sign.SignerId == account));

    private static string Jod(long minor) => (minor / 1000m).ToString("0.###", CultureInfo.InvariantCulture);
}
