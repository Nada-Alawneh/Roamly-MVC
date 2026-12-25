using System.Globalization;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Roamly.Web.Data;
using Roamly.Web.Data.Entities;
using Roamly.Web.Services.Auth;
using Roamly.Web.Services.Catalog;

namespace Roamly.Web.Services.Email;

// Queues the invoice email in the same transaction as the record it describes. The outbox delivers it by SMTP.
public static class InvoiceMail
{
    public static async Task QueueAsync(RoamlyDbContext db, Guid accountId, string type, Guid id, string title,
        long amountMinor, string currency, CancellationToken ct, Booking? booking = null)
    {
        var account = await db.Accounts.FindAsync([accountId], ct);
        var money = await db.Currencies.FindAsync([currency], ct);
        if (account is null || money is null) return;
        var arabic = account.PreferredLanguage == "ar";
        var amount = (amountMinor / (decimal)Math.Pow(10, money.MinorUnitDigits))
            .ToString($"F{money.MinorUnitDigits}", CultureInfo.InvariantCulture) + " " + (!arabic ? currency : currency switch { "JOD" => "د.أ.", "USD" => "دولار أمريكي", _ => currency });
        if (arabic && booking is not null)
            title = (await BookingContent.ArabicTitlesAsync(db, [booking.BookingId], ct)).GetValueOrDefault(booking.BookingId, title);
        else if (type == "subscription")
            title = title switch
            {
                "Registration" => arabic ? "رسوم التسجيل لمرة وحدة" : "One-time registration fee",
                "Monthly" => arabic ? "الاشتراك الشهري" : "Monthly plan",
                "Annual" => arabic ? "الاشتراك السنوي" : "Annual plan",
                _ => title
            };
        var kind = type switch
        {
            "payment" => arabic ? "فاتورة حجز" : "Booking invoice",
            "transfer" => arabic ? "إشعار تحويل" : "Transfer statement",
            "refund" => arabic ? "إيصال استرداد" : "Refund receipt",
            _ => arabic ? "فاتورة اشتراك" : "Subscription invoice"
        };
        // Commissions are not mailed, so Roamly issues every one of these.
        var to = await db.PartnerProfiles.Where(row => row.AccountId == accountId).Select(row => row.BusinessName).FirstOrDefaultAsync(ct) ?? account.DisplayName;
        var details = "";
        if (booking is not null)
        {
            var partner = await db.PartnerProfiles.Where(row => row.AccountId == booking.PartnerId).Select(row => row.BusinessName).FirstOrDefaultAsync(ct);
            details = arabic
                ? $"\nمقدّم الخدمة: {partner}\nتاريخ الزيارة: {booking.ServiceDate:yyyy-MM-dd}\nعدد الضيوف: {booking.PartySize}"
                : $"\nProvided by: {partner}\nVisit date: {booking.ServiceDate:yyyy-MM-dd}\nGuests: {booking.PartySize}";
        }
        var message = arabic
            ? $"من: روملي\nإلى: {to}\nمقابل: {title}{details}\nالمبلغ: {amount}\nرقم الفاتورة: {Number(id)}\nافتح «الفواتير والإيصالات» في روملي لعرضها أو طباعتها."
            : $"From: Roamly\nTo: {to}\nFor: {title}{details}\nAmount: {amount}\nInvoice number: {Number(id)}\nOpen Billing and receipts in Roamly to view or print it.";
        db.Notifications.Add(new Notification
        {
            AccountId = accountId, EventKey = $"invoice:{type}:{id:N}", Channel = "Email", Status = "Pending",
            NextAttemptUtc = DateTime.UtcNow,
            PayloadJson = JsonSerializer.Serialize(new AccountMailService.MailContent($"{kind} · Roamly", message, arabic ? "ar" : "en"),
                JsonSerializerOptions.Web)
        });
    }

    public static string Number(Guid id) => "RM-" + id.ToString("N")[..10].ToUpperInvariant();
}
