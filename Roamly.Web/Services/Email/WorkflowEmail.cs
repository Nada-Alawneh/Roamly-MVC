namespace Roamly.Web.Services.Email;

internal static class WorkflowEmail
{
    public static bool Covers(string key) => key.Split(':', 2)[0] is
        "hosting" or "activity" or "booking" or "offer" or "payout" or "service-agreement";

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
            ("activity" or "hosting", "Signed" or "SignedTogether") => ("Both sides signed the agreement", "الطرفين وقّعوا الاتفاقية"),
            ("booking", "PendingPayment") => ("Booking saved. Next step: signatures", "انحفظ الحجز. الخطوة الجاية التوقيع"),
            ("service-agreement", "ready") => ("Both sides signed. You can pay now", "الطرفين وقّعوا. بتقدر تدفع هسا"),
            ("booking", "Confirmed") => ("Booking confirmed", "تم تأكيد الحجز"),
            ("booking", "Expired") => ("Reservation expired", "انتهت صلاحية الحجز"),
            ("booking", "Cancelled") => ("Booking cancelled", "تم إلغاء الحجز"),
            ("offer", "Offered") => ("A private package offer is ready", "وصلك عرض خاص للباقة"),
            ("offer", "Accepted") => ("Private package offer accepted", "تم قبول العرض الخاص للباقة"),
            ("payout", _) => ("Your share of a booking was taken back", "انسحبت حصتك من حجز"),
            _ => ("Roamly workflow update", "تحديث على أحد طلبات روملي")
        };

        // One sentence that tells the reader what to do next. The button opens the notice, and the notice opens its own page.
        var (step, stepArabic) = (parts[0], state) switch
        {
            ("hosting", "Pending") => ("Check the dish, date and number of guests, then accept or decline.", "شوفي الأكلة والموعد وعدد الضيوف، وبعدها وافقي أو ارفضي."),
            ("hosting", "Accepted") or ("activity", "Confirmed") => ("Next step: read the agreement and sign it.", "الخطوة الجاية: اقرأ الاتفاقية ووقّعها."),
            ("hosting", "Rejected") or ("activity", "Declined") => ("Open it to see the reason, then choose someone else.", "افتحه لتشوف السبب، وبعدها اختار حدا ثاني."),
            ("activity", "Signed" or "SignedTogether") => ("Travelers can book the package once every activity in it is signed.", "المسافر بيقدر يحجز الباقة أول ما تتوقّع كل أنشطتها."),
            ("hosting", "Signed" or "SignedTogether") => ("You can sell the dish as a service, or give it to a travel agency inside a package.", "بتقدر تعرض الطبخة كخدمة لحالها، أو تعطيها لمكتب ضمن باقة."),
            ("activity", "Pending") => ("Check the activity and its date, then send your price.", "شوف النشاط وموعده، وبعدها ابعت سعرك."),
            ("activity", "NeedsDetails") => ("Open it and answer the supplier's question.", "افتحه ورد على سؤال المزوّد."),
            ("activity", "Quoted") => ("Review the price, then agree to it.", "راجع السعر، وبعدها وافق عليه."),
            ("booking", "PendingPayment") => ("Both sides sign first, then the traveler pays. The seat is held for up to 24 hours.", "الطرفين بيوقّعوا أول، وبعدها المسافر بيدفع. المقعد محجوز لمدة 24 ساعة."),
            ("service-agreement", "ready") => ("Open your booking and pay to confirm it. The seat is held for up to 24 hours from the time you booked.", "افتح حجزك وادفع عشان يتأكد. المقعد محجوز لمدة 24 ساعة من وقت الحجز."),
            ("booking", "Confirmed") => ("Signed and paid. The invoice is in Billing and receipts.", "الاتفاق موقّع والدفع وصل. الفاتورة موجودة بالفواتير والإيصالات."),
            ("booking", "Expired") => ("Signing or payment was not finished in time. You can book again.", "التوقيع أو الدفع ما خلص بالوقت المحدد. بتقدر تحجز من جديد."),
            ("booking", "Cancelled") => ("This booking will not go ahead. Any amount paid is shown in Billing and receipts.", "هالحجز ما رح يكمل. وأي مبلغ اندفع بتلاقيه بالفواتير والإيصالات."),
            ("offer", "Offered") => ("Review the details and the price, then accept and book.", "راجع التفاصيل والسعر، وبعدها اقبل واحجز."),
            ("payout", _) => ("The booking was refunded to the traveler. The details are in Billing and receipts.", "الحجز انلغى ورجع المبلغ للمسافر. التفاصيل بالفواتير والإيصالات."),
            _ => ("Open your Roamly notifications to see the details.", "افتح إشعاراتك في روملي لتشوف التفاصيل.")
        };
        return arabic ? (translated, stepArabic) : (english, step);
    }
}
