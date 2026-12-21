using System.Text.Json;
using Roamly.Web.Data;
using Roamly.Web.Data.Entities;

namespace Roamly.Web.Services.Auth;

public sealed class AccountMailService(RoamlyDbContext db)
{
    public sealed record MailContent(string Subject, string Message, string Language = "en");

    public void Queue(Account account, string key, string subject, string message)
    {
        var content = new MailContent(subject, message);
        if (account.PreferredLanguage == "ar")
        {
            content = subject switch
            {
                "Roamly application received" => new("استلمنا طلب التسجيل في روملي", "طلبك قيد المراجعة. سجّل الدخول بكلمة المرور اللي اخترتها لتتابع حالته.", "ar"),
                "Welcome to Roamly" => new("أهلًا في روملي", "حساب المسافر جاهز.", "ar"),
                "Verify your Roamly email" => new("أكّد بريدك على روملي", "أكّد إن عنوان البريد الإلكتروني إلك.", "ar"),
                "Reset your Roamly password" => new("غيّر كلمة مرور روملي", "وصلنا طلب لتغيير كلمة المرور. استخدم الرابط لاختيار كلمة جديدة. إذا ما طلبت التغيير، تجاهل الرسالة.", "ar"),
                "Your Roamly application is approved" => new("وافقنا على طلبك في روملي", "سجّل الدخول وغيّر كلمة المرور عشان تفتح لوحة حسابك.", "ar"),
                "Decision on your Roamly application" => new("قرار بخصوص طلبك في روملي", "تم رفض طلب التسجيل. " + message["Your application was rejected. ".Length..], "ar"),
                "More information needed for your Roamly application" => new("بدنا توضيح لطلبك في روملي", "روملي بحاجة لمعلومات إضافية. " + message["Roamly needs more information. ".Length..], "ar"),
                _ => content
            };
        }

        var notice = new Notification
        {
            AccountId = account.AccountId, EventKey = key, Channel = "Email", Status = "Pending",
            NextAttemptUtc = DateTime.UtcNow,
            PayloadJson = JsonSerializer.Serialize(content, JsonSerializerOptions.Web)
        };
        db.Notifications.Add(notice);
        if (key.StartsWith("review:", StringComparison.Ordinal))
        {
            db.Notifications.Add(new Notification
            {
                AccountId = account.AccountId, EventKey = key, Channel = "InApp", Status = "Pending",
                PayloadJson = JsonSerializer.Serialize(new { Title = "Application review updated", Link = "/inbox" }, JsonSerializerOptions.Web)
            });
        }
    }
}
