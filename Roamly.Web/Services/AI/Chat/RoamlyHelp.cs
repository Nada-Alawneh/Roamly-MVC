namespace Roamly.Web.Services.AI;

public static class RoamlyHelp
{
    public static string Workspace(string? role, bool arabic) => (role, arabic) switch
    {
        ("Supplier", false) => "Open Services to add a service as a draft and publish it. Sign new requests in Service bookings, and send your price to travel agencies in Agency activity requests. Choose a host by her dishes in Local hosts and send her a request, then follow her answer in Hosting requests.",
        ("Supplier", true) => "من «الخدمات» أضف خدمة كمسودة وانشرها. من «حجوزات الخدمات» وقّع الطلبات الجديدة، ومن «طلبات الأنشطة من المكاتب» ابعث سعرك للمكتب. واختار مضيفة من «المضيفات المحليات» حسب أكلاتها وابعثلها طلب، وتابع الرد من «طلبات الاستضافة».",
        ("Agency", false) => "Open Packages to create a package, fill in its days with transport and hotels, agree activity prices with suppliers, then publish. Sign new bookings in Package reservations, and answer travelers in Package change requests.",
        ("Agency", true) => "من «الباقات» أنشئ باقة وعبّي أيامها مع النقل والفنادق، واتفق مع المزوّدين على أسعار الأنشطة، وبعدها انشرها. وقّع الحجوزات الجديدة من «حجوزات الباقات»، ورد على المسافرين من «طلبات تعديل الباقات».",
        ("Host", false) => "Open My requests to see the dish, date, guests and your fee. Accept it, decline it, or ask the supplier a question on the same page.",
        ("Host", true) => "افتحي «طلباتي» لتشوفي الطبخة والموعد وعدد الضيوف وأجرك. من نفس الصفحة بتوافقي أو بتعتذري أو بتسألي المزوّد.",
        ("Admin", false) => "Open Accounts and approvals to review applications, or Refund requests to decide on refunds for confirmed bookings. Use Billing and receipts for payment records.",
        ("Admin", true) => "افتح الحسابات والموافقات لمراجعة الطلبات، أو «طلبات الاسترداد» لتوافق عليها أو ترفضها، والفواتير والإيصالات للاطّلاع على سجلات الدفع.",
        (_, true) => "من «خطّط رحلتي» بتجهّز خطتك مجانًا، ومن «الخدمات والباقات» بتتصفّح العروض وبتحجز. بعد تسجيل الدخول بتلاقي خططك وحجوزاتك في «رحلاتي»، و«الحكاية الأردنية» بتعرّفك على الأماكن.",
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
                arabic ? "افتح «رحلاتي» لتلاقي برامجك المحفوظة، ومن هناك بتعدّل الأيام أو بتحذف البرنامج. إذا كان التعديل على باقة حجزتها، افتح الحجز وراسل مكتب السياحة والسفر."
                    : "Open My Trips to find your saved itineraries. There you can edit the days or delete one. For changes to a booked package, open the booking and contact the travel agency.",
            "where can i ask about cancellations" or "وين بقدر أسأل عن الإلغاء" or "أين أسأل عن الإلغاء" =>
                arabic ? "افتح الحجز من «رحلاتي»، وراجع شروط الإلغاء الخاصة فيه. إذا بدك تستفسر، راسل المزوّد أو المكتب من «الرسائل»."
                    : "Open the booking in My Trips and review its cancellation terms. Use Messages to ask the supplier or agency about that booking.",
            "is trip planning free" or "is planning free" or "is it free" or "هل التخطيط مجاني" or "هل الخطة مجانية" or "التخطيط مجاني" =>
                TravelerPricing(arabic),
            _ => null
        };
    }

    public static string TravelerPricing(bool arabic) => arabic
        ? "التخطيط وحفظ الخطط مجاني، وما في اشتراك للمسافر. الدفع بس لما تحجز خدمة أو باقة، حسب السعر المعروض."
        : "Planning and saving itineraries is free, and travelers do not pay a subscription. You pay only when you book a service or package, at the price shown.";

    public static string Unavailable(bool arabic) => arabic
        ? "ما قدرت أجيب هسا جواب موثوق لهالسؤال. جرّب تحدد الوجهة أو العرض أو السجل اللي بتسأل عنه."
        : "I couldn't produce a reliable answer right now. Try naming the destination, offer, or record you are asking about.";
}
