namespace Roamly.Web.Services.Dashboards;

/// <summary>
/// The flow chart each account sees: who acts at every step, on which page, and the status that follows.
/// Status names are the ones the site itself shows. Keep this in step with the controllers.
/// </summary>
public static class RoleFlows
{
    public sealed record Text(string En, string Ar);
    /// <summary>Who is Traveler, Supplier, Agency, Host, Admin or Roamly (the site does it by itself).</summary>
    public sealed record Step(string Who, Text Name, Text Detail, Text? Page = null, string? Link = null, Text? Status = null, Text? Otherwise = null);
    public sealed record Flow(string Id, Text Title, Text Ends, IReadOnlyList<Step> Steps);

    public static readonly IReadOnlyDictionary<string, Text> Actors = new Dictionary<string, Text>
    {
        ["Traveler"] = new("Traveler", "المسافر"), ["Supplier"] = new("Supplier", "المزوّد"),
        ["Agency"] = new("Travel agency", "مكتب السياحة والسفر"), ["Host"] = new("Local host", "المضيفة المحلية"),
        ["Admin"] = new("Admin", "الأدمن"), ["Roamly"] = new("Roamly (automatic)", "روملي (تلقائي)")
    };

    private static Text T(string en, string ar) => new(en, ar);

    public static IReadOnlyList<Flow> For(string role) => role switch
    {
        "Supplier" => [Join("Supplier"), Booking("Supplier"), AgencyActivity("Supplier"), Hosting("Supplier"), Refund("Supplier"), DateChange("Supplier")],
        "Agency" => [Join("Agency"), Package(), Booking("Agency"), PackageChange("Agency"), Refund("Agency")],
        "Host" => [Join("Host"), Hosting("Host")],
        "Admin" => [Review(), Suspension(), Refund("Admin"), DateChange("Admin")],
        _ => [Start(), Booking("Traveler"), PackageChange("Traveler"), Refund("Traveler"), DateChange("Traveler")]
    };

    private static Flow Join(string role)
    {
        var partner = role != "Host";
        List<Step> steps =
        [
            new(role, T("Create the account", "إنشاء الحساب"), role == "Host"
                    ? T("Enter your details, home, dishes and the days you receive guests.", "أدخلي بياناتك وبيتك وأطباقك وأيام استقبال الضيوف.")
                    : T("Enter your details and your company details.", "أدخل بياناتك وبيانات شركتك."),
                T("Sign-up page", "صفحة إنشاء الحساب")),
            new(role, T("Confirm the email", "تأكيد البريد الإلكتروني"), T("Type the code that arrives by email.", "اكتب الرمز اللي بيوصلك على البريد."),
                Status: T("Waiting for approval", "بانتظار الموافقة")),
            new("Admin", T("Review the application", "مراجعة الطلب"), T("The admin approves, asks for more information, or rejects with a reason. You receive the decision by email.", "الأدمن بيوافق أو بيطلب توضيح أو بيرفض مع السبب. القرار بيوصلك على البريد."),
                Status: T("Approved", "تمت الموافقة"), Otherwise: T("More information: answer in the application messages. Rejected: the account cannot work.", "إذا طلب توضيح: رد من رسائل طلب التسجيل. إذا مرفوض: الحساب ما بيشتغل.")),
            new(role, T("Choose a new password", "تغيير كلمة المرور"), T("Required at the first sign-in after approval.", "إجباري بأول دخول بعد الموافقة."),
                T("Sign-in page", "صفحة تسجيل الدخول"))
        ];
        if (partner)
        {
            steps.Add(new(role, T("Pay the registration fee", "دفع رسوم التسجيل"), T("Paid once. The payment is a simulation.", "بتندفع مرة وحدة. الدفع محاكاة."),
                T("Manage subscription", "إدارة الاشتراك"), "/subscriptions", T("Paid", "مدفوع")));
            steps.Add(new(role, T("Choose the monthly or annual plan", "اختيار الاشتراك الشهري أو السنوي"), T("Nothing can be published without an active plan.", "بدون اشتراك فعّال ما بتقدر تنشر."),
                T("Manage subscription", "إدارة الاشتراك"), "/subscriptions", T("Active", "نشط"), T("The plan ends: renew it to keep publishing.", "إذا خلص الاشتراك: جدّده عشان تضل تنشر.")));
        }
        if (role == "Supplier")
            steps.Add(new("Supplier", T("Add a service and publish it", "إضافة خدمة ونشرها"), T("Save it, check it, then publish it for travelers.", "احفظها وراجعها، وبعدين انشرها للمسافرين."),
                T("Services", "الخدمات"), "/supplierDashboard/catalog", T("Published", "منشورة")));
        if (role == "Host")
            steps.Add(new("Host", T("Keep your profile ready", "تجهيز ملفك"), T("Your dishes, photos and days appear to suppliers.", "أطباقك وصورك وأيامك بتظهر للمزوّدين."),
                T("My Profile", "ملفي الشخصي"), "/hosting/profile", T("Ready for requests", "جاهزة للطلبات")));
        return new("join", T("Opening the account", "فتح الحساب"), T("From sign-up until you can work.", "من التسجيل لحد ما تبلّش شغل."), steps);
    }

    private static Flow Start() => new("join", T("Opening the account", "فتح الحساب"), T("Travelers pay no subscription.", "المسافر ما بيدفع أي اشتراك."),
    [
        new("Traveler", T("Create the account", "إنشاء الحساب"), T("Name, email and password.", "الاسم والبريد وكلمة المرور."), T("Sign-up page", "صفحة إنشاء الحساب")),
        new("Traveler", T("Confirm the email", "تأكيد البريد الإلكتروني"), T("Type the code that arrives by email.", "اكتب الرمز اللي بيوصلك على البريد."), Status: T("Active", "نشط")),
        new("Traveler", T("Plan the trip", "تخطيط الرحلة"), T("Enter where you come from, your budget and interests, then generate the plan.", "أدخل من وين جاي وميزانيتك واهتماماتك، وبعدين ولّد الخطة."),
            T("Plan my trip", "خطّط رحلتي"), "/jordan/plan"),
        new("Traveler", T("Choose an offer", "اختيار عرض"), T("A local experience from a supplier, or a full package from a travel agency.", "تجربة محلية من مزوّد، أو باقة كاملة من مكتب سياحة وسفر."),
            T("Services and packages", "الخدمات والباقات"), "/jordan/offers")
    ]);

    private static Flow Booking(string role)
    {
        var seller = role == "Traveler" ? "Supplier" : role;
        var sellerName = role == "Traveler"
            ? T("The supplier or agency signs", "توقيع المزوّد أو المكتب")
            : role == "Agency" ? T("The agency signs", "توقيع المكتب") : T("The supplier signs", "توقيع المزوّد");
        var page = role switch
        {
            "Supplier" => (T("Service bookings", "حجوزات الخدمات"), "/supplierDashboard/catalog/bookings"),
            "Agency" => (T("Package reservations", "حجوزات الباقات"), "/agencyDashboard/package-studio/bookings"),
            _ => (T("My Trips", "رحلاتي"), "/jordan/my-trips")
        };
        return new("booking", T("A booking", "الحجز"), T("Signing and payment must finish within 24 hours.", "التوقيع والدفع لازم يخلصوا خلال 24 ساعة."),
        [
            new("Traveler", T("Reserve", "الحجز"), T("Choose the date and number of guests, then review the total.", "اختيار التاريخ وعدد الأشخاص ومراجعة المبلغ."),
                Status: T("Payment pending", "بانتظار الدفع")),
            new("Traveler", T("The traveler signs the agreement", "توقيع المسافر على الاتفاقية"), T("Read the terms and sign on screen.", "قراءة الشروط والتوقيع على الشاشة.")),
            new(seller, sellerName, T("The same agreement, signed by the other side.", "نفس الاتفاقية، بيوقعها الطرف التاني."), role == "Traveler" ? null : page.Item1, role == "Traveler" ? null : page.Item2,
                Otherwise: T("Not finished in 24 hours: the reservation expires. The traveler can also cancel before paying.", "إذا ما خلصت خلال 24 ساعة: بينتهي الحجز. والمسافر بيقدر يلغي قبل الدفع.")),
            new("Traveler", T("Pay the total", "دفع المبلغ"), T("One payment, simulated. No real money moves.", "دفعة وحدة، محاكاة. ما بتتحرك مصاري حقيقية."), Status: T("Confirmed", "مؤكّد")),
            new("Roamly", T("Invoices and transfer", "الفواتير والتحويل"), T("The traveler gets an invoice. 80% is recorded for the provider and 20% is Roamly's commission.", "المسافر بتوصله فاتورة. 80% بتتسجل لمقدّم الخدمة و20% عمولة روملي."),
                T("Billing and receipts", "الفواتير والإيصالات"), "/billing", T("Transferred", "تم التحويل"))
        ]);
    }

    private static Flow AgencyActivity(string role) => new("activity", T("A request from a travel agency", "طلب من مكتب سياحة وسفر"), T("The agency adds your activity to its package.", "المكتب بيضيف نشاطك على باقته."),
    [
        new("Agency", T("Send the request", "إرسال الطلب"), T("Day, time, place and number of guests.", "اليوم والساعة والمكان وعدد الأشخاص."), Status: T("Waiting for your price", "بانتظار سعرك")),
        new("Supplier", T("Send the price", "إرسال السعر"), T("One price for the whole group.", "سعر واحد للمجموعة كلها."), T("Agency activity requests", "طلبات الأنشطة من المكاتب"), "/agencyDashboard/package-studio/supplier",
            T("Price sent", "وصل عرض سعر"), T("You cannot do it: decline with a reason.", "إذا ما بتقدر: ارفض مع السبب.")),
        new("Agency", T("Agree to the price", "الموافقة على السعر"), T("The activity is added to that day.", "النشاط بينضاف على اليوم المطلوب."), Status: T("Confirmed", "مؤكّد")),
        new("Supplier", T("Both sign the agreement", "توقيع الطرفين على الاتفاقية"), T("You and the agency sign the same page.", "إنت والمكتب بتوقعوا نفس الاتفاقية."), T("Agency activity requests", "طلبات الأنشطة من المكاتب"), "/agencyDashboard/package-studio/supplier")
    ]);

    private static Flow Hosting(string role) => new("hosting", T("A hosting request", "طلب استضافة"), T("A supplier asks a local host to cook for guests.", "المزوّد بيطلب من مضيفة محلية تطبخ للضيوف."),
    [
        new("Supplier", T("Choose a host and send the request", "اختيار المضيفة وإرسال الطلب"), T("Dish, date, number of guests and her fee.", "الطبق والتاريخ وعدد الضيوف وأجر المضيفة."),
            role == "Supplier" ? T("Local hosts", "المضيفات المحليات") : null, role == "Supplier" ? "/hosting/hosts" : null, T("Waiting for the host", "بانتظار المضيفة")),
        new("Host", T("Ask and answer in the chat, then accept", "الاستفسار بالمحادثة، وبعدين القبول"), T("Both sides can write and attach photos.", "الطرفين بيقدروا يكتبوا ويرفقوا صور."),
            role == "Host" ? T("My requests", "طلباتي") : T("Hosting requests", "طلبات الاستضافة"), "/hosting", T("Accepted", "مقبول"),
            T("Rejected: the host writes the reason.", "إذا انرفض: المضيفة بتكتب السبب.")),
        new(role, T("Both sign the agreement", "توقيع الطرفين على الاتفاقية"), T("The supplier and the host each sign.", "المزوّد والمضيفة كل واحد بيوقّع."),
            role == "Host" ? T("My requests", "طلباتي") : T("Hosting requests", "طلبات الاستضافة"), "/hosting"),
        new("Supplier", T("Publish the cooking experience", "نشر تجربة الطبخ"), T("The supplier turns the request into a service travelers can book. The host pays nothing and receives the full fee.", "المزوّد بيحوّل الطلب لخدمة بيحجزها المسافر. المضيفة ما بتدفع إشي وأجرها كامل."),
            role == "Supplier" ? T("Services", "الخدمات") : null, role == "Supplier" ? "/supplierDashboard/catalog" : null, T("Published", "منشورة"))
    ]);

    private static Flow Package() => new("package", T("Building a package", "تجهيز باقة"), T("From a draft until travelers can book it.", "من المسودة لحد ما يحجزها المسافر."),
    [
        new("Agency", T("Create the package", "إنشاء الباقة"), T("Name, dates, price and number of seats.", "الاسم والتواريخ والسعر وعدد المقاعد."), T("Packages", "الباقات"), "/agencyDashboard/package-studio/packages", T("Draft", "مسودة")),
        new("Agency", T("Fill in every day", "تعبئة كل يوم"), T("Place, transport, and the hotel for each night.", "المكان والنقل والفندق لكل ليلة."), T("Packages", "الباقات"), "/agencyDashboard/package-studio/packages"),
        new("Agency", T("Ask suppliers for activities (optional)", "طلب أنشطة من المزوّدين (اختياري)"), T("The supplier sends a price and you agree to it, then both sign.", "المزوّد بيبعت سعر وإنت بتوافق، وبعدين الطرفين بيوقعوا."),
            Status: T("Confirmed", "مؤكّد"), Otherwise: T("Every request must be confirmed or removed before publishing.", "كل طلب لازم يتأكد أو ينشال قبل النشر.")),
        new("Agency", T("Publish the package", "نشر الباقة"), T("Needs an active plan.", "بدها اشتراك فعّال."), T("Packages", "الباقات"), "/agencyDashboard/package-studio/packages", T("Published", "منشورة"))
    ]);

    private static Flow PackageChange(string role) => new("change", T("Changing a package", "تعديل باقة"), T("Before booking, when the traveler wants something different.", "قبل الحجز، لما المسافر بده إشي مختلف."),
    [
        new("Traveler", T("Ask for a change", "طلب تعديل"), T("From the package card, write what you want.", "من بطاقة الباقة، اكتب شو بدك."), Status: T("Waiting for the agency", "بانتظار المكتب")),
        new("Agency", T("Send an offer", "إرسال عرض"), T("The new arrangements and price.", "الترتيب الجديد والسعر."), T("Package conversations", "محادثات الباقات"), "/package-changes", T("Offer sent", "تم إرسال العرض")),
        new("Traveler", T("Accept the offer and book it", "قبول العرض وحجزه"), T("Then signing and payment as in any booking.", "بعدها التوقيع والدفع زي أي حجز."),
            role == "Traveler" ? T("Package conversations", "محادثات الباقات") : null, role == "Traveler" ? "/package-changes" : null, T("Accepted", "مقبول"))
    ]);

    private static Flow Refund(string role) => new("refund", T("A refund", "استرداد المبلغ"), T("Only for a confirmed and paid booking.", "بس للحجز المؤكد والمدفوع."),
    [
        new(role == "Admin" ? "Traveler" : role, T("Request the refund", "طلب الاسترداد"), T("The traveler or the provider writes the reason.", "المسافر أو مقدّم الخدمة بيكتب السبب."), Status: T("Refund requested", "طلب استرداد")),
        new("Admin", T("Decide", "القرار"), T("The admin approves or declines the request.", "الأدمن بيوافق أو بيرفض الطلب."), role == "Admin" ? T("Refund requests", "طلبات الاسترداد") : null, role == "Admin" ? "/refunds" : null,
            T("Refunded", "تم الاسترداد"), T("Declined: the booking stays confirmed.", "إذا انرفض: الحجز بيضل مؤكد.")),
        new("Roamly", T("Cancel and record", "الإلغاء والتسجيل"), T("The booking is cancelled, the transfers are reversed and a refund receipt is issued.", "الحجز بينلغي، التحويلات بتنعكس، وبيطلع إيصال استرداد."), Status: T("Cancelled", "ملغي"))
    ]);

    private static Flow DateChange(string role) => new("date", T("Changing a confirmed booking", "تعديل حجز مؤكد"), T("The old arrangements stay until the traveler accepts.", "الترتيب القديم بيضل لحد ما المسافر يوافق."),
    [
        new(role == "Agency" ? "Agency" : "Supplier", T("Propose the change", "اقتراح التعديل"), role == "Agency" ? T("New arrangements, with the reason. Package dates stay fixed.", "ترتيب جديد مع السبب. تواريخ الباقة ما بتتغير.")
            : T("The supplier or the agency sends new arrangements with the reason. Only a single service can move its date.", "المزوّد أو المكتب بيبعت ترتيب جديد مع السبب. بس الخدمة المفردة بتقدر تغيّر تاريخها."), Status: T("Waiting for the traveler", "بانتظار المسافر")),
        new("Traveler", T("Accept or decline", "الموافقة أو الرفض"), T("The traveler decides.", "المسافر هو اللي بيقرر."), role == "Traveler" ? T("My Trips", "رحلاتي") : null, role == "Traveler" ? "/jordan/my-trips" : null,
            T("Accepted", "مقبول"), T("Declined: the booking does not change.", "إذا رفض: الحجز ما بيتغير.")),
        new("Admin", T("Follow up", "المتابعة"), T("Cases that are not accepted appear to the admin.", "الحالات اللي ما انقبلت بتظهر عند الأدمن."), role == "Admin" ? T("Booking cases", "حالات الحجوزات") : null, role == "Admin" ? "/booking-alternatives" : null)
    ]);

    private static Flow Review() => new("review", T("A new application", "طلب تسجيل جديد"), T("For suppliers, travel agencies and local hosts.", "للمزوّدين ومكاتب السياحة والمضيفات."),
    [
        new("Roamly", T("The application arrives", "وصول الطلب"), T("After the applicant confirms the email.", "بعد ما صاحب الطلب يأكّد بريده."), Status: T("Waiting for approval", "بانتظار الموافقة")),
        new("Admin", T("Open the account", "فتح الحساب"), T("Read the details and the application messages.", "قراءة التفاصيل ورسائل الطلب."), T("Accounts and approvals", "الحسابات والموافقات"), "/adminDashboard/account-reviews"),
        new("Admin", T("Approve, ask, or reject", "موافقة أو توضيح أو رفض"), T("Asking and rejecting need a reason. The applicant gets it by email.", "التوضيح والرفض لازم إلهم سبب، وبيوصل لصاحب الطلب على البريد."),
            Status: T("Approved", "تمت الموافقة"), Otherwise: T("Rejected: the decision is final.", "إذا مرفوض: القرار نهائي."))
    ]);

    private static Flow Suspension() => new("suspend", T("Suspending an account", "تعليق حساب"), T("For an account that breaks the rules. Admin accounts cannot be suspended.", "لحساب مخالف. حساب الأدمن ما بينعلّق."),
    [
        new("Admin", T("Suspend with a reason", "التعليق مع السبب"), T("Sign-in stops and the offers are hidden.", "بيوقف تسجيل الدخول وبتختفي العروض."), T("Accounts and approvals", "الحسابات والموافقات"), "/adminDashboard/account-reviews", T("Suspended", "موقوف")),
        new("Admin", T("Reactivate", "إعادة التفعيل"), T("The account works again.", "الحساب بيرجع يشتغل."), T("Accounts and approvals", "الحسابات والموافقات"), "/adminDashboard/account-reviews", T("Active", "نشط"))
    ]);
}
