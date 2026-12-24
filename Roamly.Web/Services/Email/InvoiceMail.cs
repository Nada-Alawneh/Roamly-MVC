using System.Globalization;
using System.Text.Json;
using Roamly.Web.Data;
using Roamly.Web.Data.Entities;
using Roamly.Web.Services.Auth;

namespace Roamly.Web.Services.Email;

// Queues the invoice email in the same transaction as the record it describes. The outbox delivers it by SMTP.
public static class InvoiceMail
{
    public static async Task QueueAsync(RoamlyDbContext db, Guid accountId, string type, Guid id, string title,
        long amountMinor, string currency, CancellationToken ct)
    {
        var account = await db.Accounts.FindAsync([accountId], ct);
        var money = await db.Currencies.FindAsync([currency], ct);
        if (account is null || money is null) return;
        var arabic = account.PreferredLanguage == "ar";
        var amount = (amountMinor / (decimal)Math.Pow(10, money.MinorUnitDigits))
            .ToString($"F{money.MinorUnitDigits}", CultureInfo.InvariantCulture) + " " + currency;
        var kind = type switch
        {
            "payment" => arabic ? "فاتورة حجز" : "Booking invoice",
            "transfer" => arabic ? "إشعار تحويل" : "Transfer statement",
            "refund" => arabic ? "إيصال استرداد" : "Refund receipt",
            _ => arabic ? "فاتورة اشتراك" : "Subscription invoice"
        };
        var message = arabic
            ? $"{title}\nالمبلغ: {amount}\nرقم الفاتورة: {Number(id)}\nافتح «الفواتير والإيصالات» في روملي لعرضها أو طباعتها."
            : $"{title}\nAmount: {amount}\nInvoice number: {Number(id)}\nOpen Billing and receipts in Roamly to view or print it.";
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
