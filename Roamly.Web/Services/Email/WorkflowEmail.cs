namespace Roamly.Web.Services.Email;

internal static class WorkflowEmail
{
    public static bool Covers(string key) => key.Split(':', 2)[0] is
        "hosting" or "activity" or "booking" or "replacement" or "offer" or "payout";

    public static (string Subject, string Body) Render(string key, bool arabic)
    {
        var parts = key.Split(':');
        var state = parts[^1];
        var (english, translated) = (parts[0], state) switch
        {
            ("hosting", "Pending") => ("New hosting request", "طلب استضافة جديد"),
            ("hosting", "Accepted") => ("Hosting request accepted", "تم قبول طلب الاستضافة"),
            ("hosting", "Rejected") => ("Hosting request declined", "تم رفض طلب الاستضافة"),
            ("activity", "Pending") => ("New supplier activity request", "طلب نشاط جديد من مكتب السياحة"),
            ("activity", "NeedsDetails") => ("Activity request needs more details", "طلب النشاط بحاجة لتوضيح"),
            ("activity", "Quoted") => ("Supplier activity quote received", "وصلك عرض سعر للنشاط"),
            ("activity", "Confirmed") => ("Supplier activity confirmed", "تم تأكيد النشاط"),
            ("activity", "Declined") => ("Supplier activity request declined", "تم رفض طلب النشاط"),
            ("activity", "Cancelled") => ("Supplier activity request cancelled", "تم إلغاء طلب النشاط"),
            ("booking", "PendingPayment") => ("Reservation recorded. Payment pending", "تم تسجيل الحجز والدفع معلّق"),
            ("booking", "Confirmed") => ("Booking confirmed", "تم تأكيد الحجز"),
            ("booking", "Expired") => ("Reservation expired", "انتهت صلاحية الحجز"),
            ("booking", "Cancelled") => ("Booking cancelled", "تم إلغاء الحجز"),
            ("replacement", "Pending") => ("Booking alternative ready for your decision", "بديل الحجز بانتظار قرارك"),
            ("replacement", "Accepted") => ("Booking alternative accepted", "تم قبول بديل الحجز"),
            ("replacement", "Declined") => ("Booking alternative declined", "تم رفض بديل الحجز"),
            ("offer", "Offered") => ("A private package offer is ready", "وصلك عرض خاص للباقة"),
            ("offer", "Accepted") => ("Private package offer accepted", "تم قبول العرض الخاص للباقة"),
            ("payout", _) => ("Payout status updated", "تغيّرت حالة المستحقات"),
            _ => ("Roamly workflow update", "تحديث على أحد طلبات روملي")
        };

        return arabic
            ? (translated, "افتح إشعاراتك في روملي لتشوف التحديث وتراجع التفاصيل.")
            : (english, "Open your Roamly notifications to see the update and review the details.");
    }
}
