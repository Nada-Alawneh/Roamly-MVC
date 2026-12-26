namespace Roamly.Web.Services.AI;

/// <summary>
/// What each role can do next. The assistant never acts by itself: it explains the steps of the real pages and links to the one
/// where the person does it. Keep the steps in step with RoleFlows and the page labels.
/// </summary>
public static class RoleActions
{
    public sealed record Link(string En, string Ar, string Url);
    /// <summary>Match lists the words that point to this topic. Steps is null when the topic only needs its link.</summary>
    private sealed record Topic(string[] Match, Link[] Links, string? En = null, string? Ar = null);

    private static readonly Link Billing = new("Billing and receipts", "الفواتير والإيصالات", "/billing"),
        Inbox = new("Open messages", "افتح الرسائل", "/inbox"),
        Subscription = new("Manage subscription", "إدارة الاشتراك", "/subscriptions"),
        Trips = new("My Trips", "رحلاتي", "/jordan/my-trips"), Offers = new("Services and packages", "الخدمات والباقات", "/jordan/offers"),
        Planner = new("Plan my trip", "خطّط رحلتي", "/jordan/plan"),
        Services = new("My services", "خدماتي", "/supplier"), NewService = new("Add a service", "أضف خدمة", "/supplier#new-service"),
        ServiceBookings = new("Service bookings", "حجوزات الخدمات", "/supplier/bookings"),
        Hosts = new("Local hosts", "المضيفات المحليات", "/hosting/hosts"), HostingRequests = new("Hosting requests", "طلبات الاستضافة", "/hosting"),
        AgencyRequests = new("Agency requests", "طلبات المكاتب", "/agency/supplier"),
        Suppliers = new("Suppliers", "المزوّدين", "/agency/suppliers"),
        SupplierRequests = new("My supplier requests", "طلباتي من المزوّدين", "/agency/requests"),
        Packages = new("My packages", "باقاتي", "/agency/packages"), NewPackage = new("Create a package", "أنشئ باقة", "/agency/packages#new-package"),
        PackageBookings = new("Package reservations", "حجوزات الباقات", "/agency/bookings"),
        PackageChats = new("Package change requests", "طلبات تعديل الباقات", "/package-changes"),
        MyRequests = new("My requests", "طلباتي", "/hosting"), MyEarnings = new("My earnings", "أرباحي", "/billing"), MyProfile = new("My profile", "ملفي", "/hosting/profile"),
        Accounts = new("Accounts and approvals", "الحسابات والموافقات", "/admin/account-reviews"), Refunds = new("Refund requests", "طلبات الاسترداد", "/refunds"),
        Cases = new("Case overview", "متابعة الحالات", "/admin/cases");

    private static readonly string[] Refund = ["refund", "money back", "سترد", "سترجع", "ترجع فلوس", "رجع فلوس", "ترجيع", "ارجع فلوس"],
        Delete = ["delete", "remove", "احذف", "حذف", "امسح", "اخفي"],
        Cancel = ["cancel", "لغي", "الغاء", "انلغ", "الغ "], Sign = ["sign the", "sign a", "signature", "agreement", "وقع", "توقيع", "اتفاقي"],
        Pay = ["pay", "ادفع", "الدفع", "دفع"], Subscribe = ["subscription", "subscribe", "renew", "اشتراك", "اجدد"],
        Money = ["earn", "transfer", "invoice", "receipt", "payment", "فاتور", "فواتير", "ارباح", "تحويل", "كسبت", "مستحق", "دخلي"],
        Messages = ["message", "inbox", "reply", "رساله", "رسائل", "اكتب رد", "اكتبيلي رد", "رد على"];

    private static readonly Dictionary<string, Topic[]> Topics = new()
    {
        ["Traveler"] =
        [
            new(Refund, [Trips], "Here is how a refund works:\n1. Open My Trips and find the confirmed booking.\n2. Press “Open booking”, then “Request a refund”.\n3. Write the reason and send the request.\nThe admin reviews it. If it is approved, the booking is cancelled and you get the full amount back. You can ask until one week after the trip.",
                "الاسترداد سهل، وهاي خطواته:\n1. افتح «رحلاتي» وشوف الحجز المؤكد.\n2. اضغط «افتح الحجز»، وبعدها «اطلب استرداد».\n3. اكتب السبب وابعت الطلب.\nالأدمن بيراجع طلبك. إذا وافق، الحجز بينلغي والمبلغ بيرجعلك كامل. وبتقدر تطلب لحد أسبوع بعد الرحلة."),
            new(Cancel, [Trips], "It depends on the payment:\n- Not paid yet: open the booking from My Trips, then press “Cancel reservation”. Nothing is charged.\n- Already paid: ask for a refund from the same place, and the admin decides.",
                "بيعتمد إذا دفعت أو لسه:\n- لسه ما دفعت: افتح الحجز من «رحلاتي»، واضغط «ألغِ الحجز». ما بينخصم منك إشي.\n- دفعت: من نفس المكان اطلب استرداد، والأدمن بيقرر."),
            new(["change", "different", "تعديل باق", "اعدل الباق", "اغير", "غير الباق"], [Offers, PackageChats], "You can ask for a change before booking a package:\n1. Open Services and packages and choose the package.\n2. Press “Request a package change” and write what you want.\n3. The agency sends you a private offer. Accept it if you like it.",
                "بتقدر تطلب تعديل على الباقة قبل ما تحجزها:\n1. افتح «الخدمات والباقات» واختار الباقة.\n2. اضغط «اطلب تعديل الباقة» واكتب شو بدك.\n3. المكتب بيبعتلك عرض خاص، وإذا عجبك بتوافق عليه."),
            new([.. Pay, .. Sign], [Trips], "Payment opens after both sides sign:\n1. Open My Trips and sign the booking agreement.\n2. Wait for the provider to sign too.\n3. Pay, and your booking is confirmed.\nEverything must finish within 24 hours of booking, and before 8 in the morning of the visit day.",
                "الدفع بيفتح بعد ما الطرفين يوقّعوا:\n1. افتح «رحلاتي» ووقّع اتفاقية الحجز.\n2. استنّى توقيع مقدّم الخدمة.\n3. ادفع، وحجزك بيتأكد.\nكل هاد لازم يخلص خلال 24 ساعة من الحجز، وقبل الساعة 8 الصبح بيوم الزيارة."),
            new(["my booking", "my reservation", "حجوزاتي"], [Trips]),
            new(["book", "reserve", "احجز", "حجز"], [Offers, Trips], "Booking takes a few steps:\n1. Open Services and packages and choose an offer.\n2. Choose the date and number of guests, and check the total.\n3. Send the booking request and sign the agreement.\n4. After the provider signs, pay and your booking is confirmed.",
                "الحجز بكم خطوة بس:\n1. افتح «الخدمات والباقات» واختار العرض اللي عجبك.\n2. حدّد التاريخ وعدد الأشخاص وشوف المبلغ.\n3. ابعت طلب الحجز ووقّع الاتفاقية.\n4. بعد ما يوقّع مقدّم الخدمة، ادفع وحجزك بيتأكد."),
            new(["plan", "itinerar", "weekend", "days", "3-day", "three-day", "خطط", "خطه", "برنامج", "ويكند", "ايام", "انصح", "تنصح"], [Planner], "Your plan is ready in minutes, and it is free:\n1. Open Plan my trip and enter where you come from, your dates and budget.\n2. Choose your interests and generate the plan.\n3. Edit it as you like, then save it in My Trips.",
                "خطتك بتجهز بدقايق، ومجانًا:\n1. افتح «خطّط رحلتي» واكتب من وين جاي وتواريخك وميزانيتك.\n2. اختار اهتماماتك وولّد الخطة.\n3. عدّلها على ذوقك واحفظها في «رحلاتي»."),
            new(Money, [Billing]), new(["trips", "رحلاتي", "محفوظ"], [Trips]), new(["package", "service", "offer", "experience", "باق", "بكج", "خدمات", "عروض", "عرض", "تجرب"], [Offers]), new(Messages, [Inbox])
        ],
        ["Supplier"] =
        [
            new(Delete, [Services], "I never remove anything for you. To hide a service from travelers:\n1. Open Services and find it in the table.\n2. Press “Unpublish”. It stays with you as a draft.\n3. Edit it and publish it again whenever you like.", "ما بحذف إشي عنك. وإذا بدك تخفي خدمة عن المسافرين:\n1. افتح «الخدمات» وشوفها بالجدول.\n2. اضغط «إلغاء النشر»، وبتضل عندك كمسودة.\n3. عدّلها وانشرها من جديد وقت ما بدك."),
            new(Refund, [ServiceBookings], "If a paid booking cannot go ahead:\n1. Open Service bookings, then press “Open booking” on the confirmed booking.\n2. Press “Request a refund”.\n3. Write the reason and send it.\nThe admin decides. If it is approved, the traveler gets the full amount and your transfer is reversed.",
                "إذا تعذّر تنفيذ حجز مدفوع:\n1. افتح «حجوزات الخدمات»، وبعدها «افتح الحجز» عند الحجز المؤكد.\n2. اضغط «اطلب استرداد».\n3. اكتب السبب وابعته.\nالأدمن بيقرر. إذا وافق، المبلغ كامل بيرجع للمسافر وتحويلك بينعكس."),
            new(["host", "cook", "مضيف", "طبخ", "استضاف"], [Hosts, HostingRequests], "To work with a local host:\n1. Open Local hosts and choose her by dish and area.\n2. Send the place, date, number of guests and her fee.\n3. When she accepts, you both sign the agreement. Nothing is sold before that.\n4. Turn the request into a service from Services and publish it.",
                "عشان تشتغل مع مضيفة محلية:\n1. افتح «المضيفات المحليات» واختار حسب الطبخة والمنطقة.\n2. ابعت المكان والموعد وعدد الضيوف وأجرها.\n3. لما توافق، بتوقّعوا الاتفاقية إنتو الاثنين. وقبلها ما بينباع إشي.\n4. من «الخدمات» حوّل الطلب لخدمة وانشرها."),
            new(["agency", "agencies", "quote", "مكتب", "مكاتب", "سعر للنشاط", "ابعت سعر"], [AgencyRequests], "To answer a travel agency:\n1. Open Agency activity requests and read the day, time and group size.\n2. Send your price, for each traveler or for the whole group, or decline with a reason.\n3. When the agency agrees, you both sign. Travelers can book only after that.",
                "عشان ترد على مكتب السياحة:\n1. افتح «طلبات الأنشطة من المكاتب» وشوف اليوم والساعة وعدد المجموعة.\n2. ابعت سعرك لكل مسافر أو للمجموعة كلها، حسب الطلب، أو ارفض مع السبب.\n3. لما المكتب يوافق، بتوقّعوا الاتفاقية. والمسافر ما بيحجز إلا بعدها."),
            new(["booking", "reservation", "حجز", "حجوز", .. Sign], [ServiceBookings], "To answer a new booking:\n1. Open Service bookings, and look at “Needs you”.\n2. Press “Review and sign”, read the terms and sign.\n3. The traveler pays and the booking is confirmed.\nIf it does not suit you, decline it before payment.",
                "عشان ترد على حجز جديد:\n1. افتح «حجوزات الخدمات»، وشوف «بانتظارك إنت».\n2. اضغط «راجع ووقّع»، اقرأ الشروط ووقّع.\n3. المسافر بيدفع والحجز بيتأكد.\nوإذا مش مناسب إلك، ارفضه قبل الدفع."),
            new(Subscribe, [Subscription], "Open Manage subscription. The registration fee is paid once, then you choose a monthly or annual plan. Your services stay published while the plan is active.",
                "افتح «إدارة الاشتراك». رسوم التسجيل بتندفع مرة وحدة، وبعدها بتختار شهري أو سنوي. خدماتك بتضل منشورة طول ما اشتراكك فعّال."),
            new(["private offer", "custom", "عرض خاص"], [Inbox], "To send a traveler a private offer:\n1. Open Messages and the traveler's chat about the service.\n2. Press “Send an offer”.\n3. Enter the date, travelers, total price and what is included.\nThe traveler reserves it from the chat, then you both sign.",
                "عشان تبعت للمسافر عرض خاص:\n1. افتح «الرسائل» ومحادثة المسافر عن الخدمة.\n2. اضغط «إرسال عرض».\n3. اكتب التاريخ والعدد والسعر الكلي وشو بيشمل.\nالمسافر بيحجزه من المحادثة، وبعدها بتوقّعوا."),
            new(["service", "experience", "publish", "offer", "خدم", "انشر", "نشر", "تجرب", "عرض"], [NewService, Services], "To add and publish a service:\n1. Open Services, then Add service.\n2. Write the name, description, place, group size and price.\n3. Save it as a draft and check it.\n4. Press Publish, and travelers can see it.",
                "عشان تضيف خدمة وتنشرها:\n1. افتح «الخدمات» واختار إضافة خدمة.\n2. اكتب الاسم والوصف والمكان وعدد المجموعة والسعر.\n3. احفظها كمسودة وراجعها.\n4. اضغط «انشر»، وبتظهر للمسافرين."),
            new(Money, [Billing]), new(Messages, [Inbox])
        ],
        ["Agency"] =
        [
            new(Delete, [Packages], "I never remove anything for you.\n- A draft is seen only by you, and you can edit it any time.\n- A published package stays open to travelers until it starts. If a confirmed booking cannot go ahead, request a refund from its page.", "ما بحذف إشي عنك.\n- المسودة ما بيشوفها غيرك، وبتقدر تعدّلها بأي وقت.\n- الباقة المنشورة بتضل ظاهرة للمسافرين لحد ما تبدأ. وإذا تعذّر حجز مؤكد، اطلب استرداده من صفحته."),
            new(Refund, [PackageBookings], "If a paid package cannot go ahead:\n1. Open Package reservations, then press “Open booking” on the confirmed booking.\n2. Press “Request a refund”.\n3. Write the reason and send it.\nThe admin decides. If it is approved, the traveler gets the full amount and the transfers are reversed.",
                "إذا تعذّر تنفيذ باقة مدفوعة:\n1. افتح «حجوزات الباقات»، وبعدها «افتح الحجز» عند الحجز المؤكد.\n2. اضغط «اطلب استرداد».\n3. اكتب السبب وابعته.\nالأدمن بيقرر. إذا وافق، المبلغ كامل بيرجع للمسافر والتحويلات بتنعكس."),
            new(["supplier", "activity", "activities", "مزود", "نشاط", "انشطه"], [Suppliers, SupplierRequests], "To get a service from a supplier:\n1. Open Suppliers, see their services and send a request.\n2. Follow it in My supplier requests until the price arrives.\n3. Add it to a draft with the same place, date and group size.\n4. You both sign, then you can publish.",
                "عشان تطلب خدمة من مزوّد:\n1. افتح «المزوّدين»، شوف خدماتهم وابعت طلب.\n2. تابعه من «طلباتي من المزوّدين» لحد ما يوصل السعر.\n3. ضيفه على مسودة فيها نفس المكان والتاريخ والعدد.\n4. بتوقّعوا إنتو الاثنين، وبعدها بتقدر تنشر."),
            new(["private offer", "custom", "change", "عرض خاص", "تعديل"], [PackageChats], "To send a private offer:\n1. Open Package change requests and the traveler's request.\n2. Enter the new program, dates and group total.\n3. Send it. When the traveler accepts, the booking opens for signing.",
                "عشان تبعت عرض خاص:\n1. افتح «محادثات الباقات» وطلب المسافر.\n2. اكتب البرنامج الجديد والتواريخ وسعر المجموعة.\n3. ابعته. لما المسافر يوافق، الحجز بيفتح للتوقيع."),
            new(["booking", "reservation", "حجز", "حجوز", .. Sign], [PackageBookings], "To answer a new booking:\n1. Open Package reservations, and look at “Needs you”.\n2. Press “Review and sign”, read the terms and sign.\n3. The traveler pays and the booking is confirmed.\nIf it does not suit you, decline it before payment.",
                "عشان ترد على حجز جديد:\n1. افتح «حجوزات الباقات»، وشوف «بانتظارك إنت».\n2. اضغط «راجع ووقّع»، اقرأ الشروط ووقّع.\n3. المسافر بيدفع والحجز بيتأكد.\nوإذا مش مناسب إلك، ارفضه قبل الدفع."),
            new(Subscribe, [Subscription], "Open Manage subscription. The registration fee is paid once, then you choose a monthly or annual plan. Your packages stay published while the plan is active.",
                "افتح «إدارة الاشتراك». رسوم التسجيل بتندفع مرة وحدة، وبعدها بتختار شهري أو سنوي. باقاتك بتضل منشورة طول ما اشتراكك فعّال."),
            new(["package", "publish", "program", "باق", "بكج", "انشر", "نشر", "برنامج"], [NewPackage, Packages], "To prepare and publish a package:\n1. Open Packages, then Create a package.\n2. Enter the name, dates, price and seats.\n3. Fill in every day: place, transport and the hotel for each night.\n4. Add supplier activities if you like. You and the supplier sign each one.\n5. Press Publish package.",
                "عشان تجهّز باقة وتنشرها:\n1. افتح «الباقات» واختار إنشاء باقة.\n2. اكتب الاسم والتواريخ والسعر وعدد المقاعد.\n3. عبّي كل يوم: المكان والنقل وفندق كل ليلة.\n4. أضف أنشطة من المزوّدين إذا بدك. وإنت والمزوّد بتوقّعوا على كل نشاط.\n5. اضغط «انشر الباقة»."),
            new(Money, [Billing]), new(Messages, [Inbox])
        ],
        ["Host"] =
        [
            new(Sign, [MyRequests], "1. Open My requests and the request you accepted.\n2. Read the agreement.\n3. Sign with your finger and save.", "١. افتحي «طلباتي» وافتحي الطلب اللي وافقتي عليه.\n٢. اقرئي الاتفاقية.\n٣. وقّعي بإصبعك واحفظي."),
            new(["photo", "picture", "dish", "days", "profile", "صور", "اطباق", "اكلاتي", "وصفاتي", "ملفي", "ايام"], [MyProfile], "1. Open My profile.\n2. Change your dishes, days or photos.\n3. Press save. Suppliers see it right away.", "١. افتحي «ملفي».\n٢. غيّري أطباقك أو أيامك أو صورك.\n٣. احفظي، والمزوّدين بيشوفوها مباشرة."),
            new([.. Money, "money", "fee", "فلوس", "اجري"], [MyEarnings]),
            new(["accept", "decline", "answer", "request", "guest", "new", "وافق", "ارفض", "اعتذر", "جاوب", "طلب", "ضيوف", "ضيف", "جديد", "مزود"], [MyRequests], "1. Open My requests and the request.\n2. See the dish, date, guests and your fee.\n3. Press “Yes, I accept”, or “No, I cannot this time” and choose the reason.", "١. افتحي «طلباتي» وافتحي الطلب.\n٢. شوفي الأكلة والموعد وعدد الضيوف وأجرك.\n٣. اضغطي «نعم، موافقة»، أو «لا، ما بقدر هالمرة» واختاري السبب."),
            new(Messages, [new("My messages", "رسائلي", "/inbox")])
        ],
        ["Admin"] =
        [
            new(["message a", "بعت رساله ل"], [Accounts]),
            new(Refund, [Refunds], "To decide on a refund:\n1. Open Refund requests and the booking.\n2. Read the reason and write a review note.\n3. Approve: the booking is cancelled and the full amount is returned. Decline: the booking stays confirmed.",
                "عشان تقرر باسترداد:\n1. افتح «طلبات الاسترداد» وافتح الحجز.\n2. اقرأ السبب واكتب ملاحظة المراجعة.\n3. إذا وافقت، الحجز بينلغي والمبلغ كامل بيرجع. إذا رفضت، الحجز بيضل مؤكد."),
            new(["suspend", "reactivat", "block", "علق", "تعليق", "تفعيل", "وقف حساب"], [Accounts], "To suspend or reactivate an account:\n1. Open Accounts and approvals and the account.\n2. Write the reason and press Suspend account. Its offers are hidden at once.\n3. Reactivate it from the same page.",
                "عشان تعلّق حساب أو ترجّعه:\n1. افتح «الحسابات والموافقات» وافتح الحساب.\n2. اكتب السبب واضغط «تعليق الحساب». عروضه بتختفي مباشرة.\n3. من نفس الصفحة بتقدر تعيد تفعيله."),
            new(["approve", "reject", "application", "applicant", "account", "وافق", "ارفض", "طلبات التسجيل", "طلب التسجيل", "صاحب طلب", "انتساب", "حساب", "كل الطلبات"], [Accounts], "To decide on an application:\n1. Open Accounts and approvals and choose the applicant.\n2. Check the details and messages.\n3. Approve, ask for clarification, or reject with a reason. The applicant gets it by email.",
                "عشان تقرر بطلب تسجيل:\n1. افتح «الحسابات والموافقات» واختار صاحب الطلب.\n2. راجع البيانات والرسائل.\n3. وافق، أو اطلب توضيح، أو ارفض مع السبب. القرار بيوصله على البريد."),
            new(["booking", "حجز", "حجوز", "service", "package", "خدم", "باق"], [Cases]), new([.. Money, "commission", "عموله"], [Billing]), new(Messages, [Inbox])
        ]
    };

    // "How do I…", "I want to…": the person asks for the steps.
    private static readonly string[] Asking = ["how do i", "how can i", "how to", "how does", "i want to", "i need to", "can i ", "كيف", "بدي ", "بدنا ", "شو اعمل", "وين ب", "بقدر ا", "ممكن ا"];
    // A command. Compared with whole words, so "my bookings" is never read as "book".
    private static readonly HashSet<string> Commands = ["delete", "remove", "احذف", "احذفي", "احذفلي", "امسح", "امسحي", "امسحلي", "اخفي", "approve", "accept", "reject", "decline", "publish", "unpublish", "book", "reserve", "cancel", "pay", "sign", "refund", "suspend", "reactivate", "renew", "subscribe",
        "وافق", "وافقي", "اقبل", "اقبلي", "ارفض", "ارفضي", "انشر", "انشرلي", "احجز", "احجزلي", "الغي", "الغيلي", "ادفع", "ادفعلي", "وقع", "وقعلي", "وقعي", "استرد", "استردلي", "علق", "فعل", "جدد", "جددلي"];

    /// <summary>The exact steps for a role's own action, or null when the question is about something else.</summary>
    public static string? Steps(string role, string question, bool arabic)
    {
        var q = RoleAnswers.Normalize(question);
        var asking = Asking.Any(word => q.Contains(word, StringComparison.Ordinal));
        // "Show all refund requests" asks to see records, not to refund anything.
        var showing = new[] { "show", "list", "اعرض", "ورجيني", "فرجيني" }.Any(word => q.StartsWith(word, StringComparison.Ordinal));
        var command = !asking && !showing && q.Split([' ', ',', '.', '،', '؟', '?', '!'], StringSplitOptions.RemoveEmptyEntries).Any(Commands.Contains);
        if ((!asking && !command) || Match(role, q) is not { En: not null } topic) return null;
        var steps = arabic ? topic.Ar! : topic.En!;
        if (!command) return steps;
        return (arabic ? role == "Host" ? "القرار إلك، وأنا بدلّك على الخطوات:\n" : "هالخطوة بتضل بإيدك، وأنا بوصّلك إلها:\n"
            : "This step stays in your hands, and I will take you to it:\n") + steps;
    }

    /// <summary>At most two pages where this role can act on the question.</summary>
    public static IReadOnlyList<Link> Links(string role, string question)
    {
        var q = RoleAnswers.Normalize(question);
        if (RoleAnswers.IsHotelQuestion(question)) return [];
        return Match(role, q)?.Links ?? [];
    }

    private static Topic? Match(string role, string normalized) =>
        Topics.GetValueOrDefault(role)?.FirstOrDefault(topic => topic.Match.Any(word => normalized.Contains(word, StringComparison.Ordinal)));
}
