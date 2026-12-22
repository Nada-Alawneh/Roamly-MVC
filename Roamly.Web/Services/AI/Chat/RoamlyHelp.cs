namespace Roamly.Web.Services.AI;

public static class RoamlyHelp
{
    public static string Workspace(string? role, bool arabic) => (role, arabic) switch
    {
        ("Supplier", false) => "In Supplier Studio, open the service catalog to create or publish experiences. Open Hosting to arrange a cooking experience and Inbox to follow up with a traveler or agency.",
        ("Supplier", true) => "من لوحة المزوّد افتح دليل الخدمات لإضافة تجربة أو نشرها. افتح الاستضافة للتنسيق مع مضيفة محلية، والرسائل للتواصل مع المسافر أو المكتب.",
        ("Agency", false) => "Open Agency Studio to build a package day by day, add transport and accommodation, and agree on supplier activities before publishing. Open Inbox to answer package questions.",
        ("Agency", true) => "من لوحة المكتب أنشئ الباقة يومًا بيوم، وأضف النقل والإقامة، واتفق مع المزوّد على الأنشطة قبل النشر. استخدم الرسائل للرد على استفسارات الباقات.",
        ("Host", false) => "Open Hosting to review the date, guest count and fee. Ask the supplier a question in the request thread before accepting or declining.",
        ("Host", true) => "افتحي الاستضافة لمراجعة الموعد والعدد والأجر. تقدري تسألي المزوّد داخل الطلب قبل الموافقة أو الرفض.",
        ("Admin", false) => "Open Accounts and approvals to review applications, or Booking cases to follow up on unresolved booking changes. Use Billing and receipts for payment records.",
        ("Admin", true) => "افتح الحسابات والموافقات لمراجعة الطلبات، أو حالات الحجز لمتابعة التغييرات المعلّقة، والفواتير والإيصالات للاطّلاع على سجلات الدفع.",
        (_, true) => "من «خطّط لرحلتي» تقدري تجهّزي خطة، ومن «الخدمات والباقات» تتصفّحي العروض. افتحي «رحلاتي» بعد تسجيل الدخول لتشوفي الخطط والحجوزات، و«الحكاية الأردنية» لتتعرّفي على الأماكن.",
        _ => "Open Plan My Trip to build an itinerary, or Services and Packages to browse offers. Sign in to open My Trips for saved plans and bookings. The Jordanian Narrative introduces places to visit."
    };

    public static string? Find(string? role, string question, bool arabic)
    {
        var query = question.Trim().ToLowerInvariant().TrimEnd('?', '؟', '.', '!').Trim();
        if (query is "what is roamly" or "what do you know about roamly" or "tell me about roamly"
            or "ايش بتعرف عن روملي" or "إيش بتعرف عن روملي" or "شو بتعرف عن روملي"
            or "شو روملي" or "شو هي روملي" or "ما هي روملي" or "احكيلي عن روملي")
            return arabic
                ? "روملي منصة سياحة بالأردن. بتقدر تخطّط رحلتك يوم بيوم وتحفظها في «رحلاتي»، تحجز تجربة مع مزوّد محلي، أو تختار باقة كاملة من مكتب سياحة وسفر. ومن «الحكاية الأردنية» بتتعرّف على الأماكن، ومن «أكلاتنا» بتكتشف قصص الأطباق التراثية."
                : "Roamly helps you explore Jordan. Build a day-by-day itinerary and save it in My Trips, book an experience with a local supplier, or choose a complete package from a travel agency. Visit The Jordanian Narrative and Our Food to explore the places and traditions behind each trip.";
        if (query is "how do i use my workspace" or "كيف أستخدم لوحة حسابي" or "كيف استخدم لوحة حسابي")
            return Workspace(role, arabic);

        return query switch
        {
            "how can i change my itinerary" or "كيف أعدل خطتي" or "كيف أعدّل خطتي" =>
                arabic ? "افتح «رحلاتي» لتلاقي خططك المحفوظة. إذا كان التعديل على باقة حجزتها، افتح الحجز وراسل مكتب السياحة والسفر."
                    : "Open My Trips to find your saved plans. For changes to a booked package, open the booking and contact the travel agency.",
            "where can i ask about cancellations" or "وين بقدر أسأل عن الإلغاء" or "أين أسأل عن الإلغاء" =>
                arabic ? "افتح الحجز من «رحلاتي»، وراجع شروط الإلغاء الخاصة فيه. إذا بدك تستفسر، راسل المزوّد أو المكتب من «الرسائل»."
                    : "Open the booking in My Trips and review its cancellation terms. Use Inbox to ask the supplier or agency about that booking.",
            _ => null
        };
    }

    public static string Unavailable(bool arabic) => arabic
        ? "ما قدرت أجيب هسا جواب موثوق لهالسؤال. جرّب تحدد الوجهة أو العرض أو السجل اللي بتسأل عنه."
        : "I couldn't produce a reliable answer right now. Try naming the destination, offer, or record you are asking about.";
}
