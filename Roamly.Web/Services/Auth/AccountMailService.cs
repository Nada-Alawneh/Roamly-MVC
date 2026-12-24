using System.Text.Json;
using Roamly.Web.Data;
using Roamly.Web.Data.Entities;

namespace Roamly.Web.Services.Auth;

// Every account email in the order a new member meets it: code, welcome or application received, decision, password.
public sealed class AccountMailService(RoamlyDbContext db)
{
    public sealed record MailContent(string Subject, string Message, string Language = "en");

    public void QueueCode(Account account) => Email(account, $"{EmailCodeService.EventPrefix}{Guid.NewGuid():N}",
        new("Your Roamly code", "Your code is on its way."), new("رمز روملي", "الرمز بالطريق.", "ar"));

    public void QueueWelcome(Account account) => Email(account, "registration:received",
        new("Welcome to Roamly", "Your email is confirmed and your traveler account is ready. Start planning your trip to Jordan."),
        new("أهلًا في روملي", "تأكّد بريدك وحساب المسافر صار جاهز. ابدأ خطّط رحلتك بالأردن.", "ar"));

    public void QueueApplicationReceived(Account account) => Email(account, "registration:received",
        new("We received your Roamly application", account.RoleCode == "Host"
            ? "Your email is confirmed and your application is with the Roamly team. We will email you the decision. After approval, you choose a new password and open your free workspace."
            : "Your email is confirmed and your application is with the Roamly team. We will email you the decision. Nothing to pay before approval."),
        new("استلمنا طلبك في روملي", account.RoleCode == "Host"
            ? "تأكّد بريدك وطلبك صار عند فريق روملي. رح نبعتلك القرار على البريد. بعد الموافقة، بتختار كلمة مرور جديدة وبتفتح لوحتك المجانية."
            : "تأكّد بريدك وطلبك صار عند فريق روملي. رح نبعتلك القرار على البريد. ما في أي دفع قبل الموافقة.", "ar"));

    public void QueueDecision(Account account, Guid reviewId, string decision, string? reason)
    {
        var (english, arabic) = decision switch
        {
            "Approved" when account.RoleCode == "Host" => (
                new MailContent("Your Roamly application is approved", "Sign in, choose a new password, and your free workspace opens."),
                new MailContent("وافقنا على طلبك في روملي", "سجّل الدخول واختار كلمة مرور جديدة، وبتفتح لوحتك المجانية.", "ar")),
            "Approved" => (
                new MailContent("Your Roamly application is approved", "Your next steps:\n1. Sign in and choose a new password.\n2. Pay the one-time registration fee.\n3. Choose a monthly or annual plan and pay. Your workspace opens right after that."),
                new MailContent("وافقنا على طلبك في روملي", "خطواتك الجاية:\n1. سجّل الدخول واختار كلمة مرور جديدة.\n2. ادفع رسوم التسجيل لمرة وحدة.\n3. اختار الاشتراك الشهري أو السنوي وادفع. لوحة حسابك بتفتح مباشرة بعدها.", "ar")),
            "Rejected" => (
                new MailContent("Decision on your Roamly application", $"Your application was not approved. {reason}"),
                new MailContent("قرار بخصوص طلبك في روملي", $"ما تمت الموافقة على طلب التسجيل. {reason}", "ar")),
            _ => (
                new MailContent("More information needed for your Roamly application", $"Roamly needs more information: {reason}\nSign in and open your application messages to reply."),
                new MailContent("بدنا توضيح لطلبك في روملي", $"روملي بحاجة لمعلومات إضافية: {reason}\nسجّل الدخول وافتح رسائل الطلب عشان ترد.", "ar"))
        };
        var key = $"review:{reviewId}:{Guid.NewGuid():N}";
        Email(account, key, english, arabic);
        InApp(account.AccountId, key, english.Subject, "/inbox");
    }

    public void QueueSuspension(Account account, bool suspended, string? reason)
    {
        var key = $"account-status:{Guid.NewGuid():N}";
        Email(account, key,
            suspended ? new("Your Roamly account is suspended", $"Your account is suspended for now. Reason: {reason}")
                : new("Your Roamly account is active again", "You can sign in and continue where you stopped."),
            suspended ? new("تم تعليق حسابك في روملي", $"حسابك معلّق حاليًا. السبب: {reason}", "ar")
                : new("حسابك في روملي رجع فعّال", "بتقدر تسجّل الدخول وتكمل من وين ما وقفت.", "ar"));
    }

    public void QueuePasswordReset(Account account) => Email(account, $"password-reset:{Guid.NewGuid():N}",
        new("Reset your Roamly password", "We received a request to reset your password. The button below works for one hour. If you didn’t request this, you can ignore this email."),
        new("غيّر كلمة مرور روملي", "وصلنا طلب لتغيير كلمة المرور. الزر تحت بيشتغل لمدة ساعة. إذا ما طلبت التغيير، تجاهل الرسالة.", "ar"));

    public void QueuePasswordChanged(Account account) => Email(account, $"password-changed:{Guid.NewGuid():N}",
        new("Your Roamly password was changed", "You can sign in with the new password now. If you didn’t make this change, reset your password from the sign-in page."),
        new("تغيّرت كلمة مرور روملي", "بتقدر تسجّل الدخول بكلمة المرور الجديدة. إذا مش إنت اللي غيّرتها، أعد تعيينها من صفحة الدخول.", "ar"));

    public void InApp(Guid accountId, string key, string title, string link) => db.Notifications.Add(new Notification
    {
        AccountId = accountId, EventKey = key, Channel = "InApp", Status = "Pending",
        PayloadJson = JsonSerializer.Serialize(new { Title = title, Link = link }, JsonSerializerOptions.Web)
    });

    private void Email(Account account, string key, MailContent english, MailContent arabic) => db.Notifications.Add(new Notification
    {
        AccountId = account.AccountId, EventKey = key, Channel = "Email", Status = "Pending", NextAttemptUtc = DateTime.UtcNow,
        PayloadJson = JsonSerializer.Serialize(account.PreferredLanguage == "ar" ? arabic : english, JsonSerializerOptions.Web)
    });
}
