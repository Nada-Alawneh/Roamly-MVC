using System.Text.RegularExpressions;

namespace Roamly.Web.Services.AI;

/// <summary>
/// Reviewed answers to the questions people ask most, in both languages. They are written by people, so they are
/// instant, correct and never invent a fact. Keep them in step with the pages and with RoleFlows.
/// </summary>
public static class Knowledge
{
    // Who: the roles that may get this answer, "Guest" for a visitor. When: every group must appear; a group is "word|word".
    private sealed record Entry(string Who, bool Writing, string[] When, string En, string Ar);

    private static readonly string[] WritingWords = ["write", "draft", "reply", "اكتب", "صيغ", "جهزلي رسال", "رد على"];

    private static readonly Entry[] Entries =
    [
        // Everyone who books: travelers and visitors.
        new("Traveler Guest", false, ["cash|كاش|نقد"],
            "No cash is taken on the day. You pay on Roamly after you and the provider sign, and you get an invoice.",
            "ما في دفع كاش بنفس اليوم. بتدفع على روملي بعد توقيعك وتوقيع مقدّم الخدمة، وبتوصلك الفاتورة."),
        new("Traveler Guest", false, ["dog|cat|pet|كلب|كلبي|قطه|بسه|حيوان"],
            "Offers do not say whether pets are welcome, so ask before you book: press “Message the provider” on the offer and wait for the answer.",
            "العروض ما بتذكر إذا الحيوانات مسموحة، فاسأل قبل ما تحجز: اضغط «راسل المزوّد» من العرض واستنّى الجواب."),
        new("Traveler Guest", false, ["family|group|people|عيله|عائله|اشخاص|مجموعه", "can i book|بقدر احجز|ممكن احجز"],
            "Yes. When you book, choose the number of guests; the page shows the seats left and the total before you send the request.",
            "آه. وإنت بتحجز اختار عدد الأشخاص، والصفحة بتبيّنلك المقاعد المتبقية والمبلغ الكلي قبل ما تبعت الطلب."),
        new("Traveler Guest", false, ["vegetarian|vegan|نباتي|بدون لحم"],
            "Yes, there is plenty without meat:\n- Hummus, falafel and foul for breakfast.\n- Mujaddara, lentils with rice and fried onion.\n- Galayet bandora, tomatoes cooked with olive oil.\n- Mezze such as mutabbal, tabbouleh and fattoush.\nBefore you book a meal, ask the supplier to confirm it can be made without meat.",
            "آه، في كثير أكل بدون لحم:\n- حمص وفلافل وفول عالفطور.\n- مجدّرة، عدس ورز مع بصل محمّر.\n- قلاية بندورة بزيت الزيتون.\n- مقبلات مثل المتبل والتبولة والفتوش.\nوقبل ما تحجز أكلة، اسأل المزوّد إذا بتنعمل بدون لحم."),
        new("Traveler Guest", false, ["nature|hiking|طبيعه|مشي|هايكنج"],
            "For nature lovers:\n- Dana: the largest nature reserve, with valley trails.\n- Wadi Rum: red desert, jeep tours and starry nights.\n- Ajloun: green forest trails in the north.\n- Wadi Mujib near the Dead Sea: walking through water, in season.\nChoose them in Plan my trip and your plan stays there.",
            "لمحبي الطبيعة:\n- ضانا: أكبر محمية طبيعية، ومسارات بالوادي.\n- وادي رم: صحرا حمرا وجولات جيب وليل مليان نجوم.\n- عجلون: مسارات بالغابة الخضرا بالشمال.\n- وادي الموجب جنب البحر الميت: مشي بالمي، بموسمه.\nاختارهم بـ«خطّط رحلتي» وبتضل خطتك فيهم."),
        new("Traveler Guest", false, ["old|elderly|senior|father|mother|parents|ختيار|الكبير|ابوي|امي|اهلي|كبار السن", "advise|advice|travel|تنصح|مسافر|رحله|اروح"],
            "For a comfortable trip with an older person:\n- Choose calm places: As-Salt, Madaba and the Dead Sea.\n- Go in spring or autumn, early in the day.\n- Old sites like Petra have long uneven walks; go slowly and rest often.\nIn Plan my trip, tick “Easy walking” and your plan avoids the hard routes.",
            "لرحلة مريحة مع كبير بالعمر:\n- اختار أماكن هادية: السلط ومادبا والبحر الميت.\n- روح بالربيع أو الخريف، وبكير بالنهار.\n- المواقع القديمة مثل البتراء فيها مشي طويل وأرض مش مستوية، امشوا على مهلكم وارتاحوا.\nوبـ«خطّط رحلتي» علّم على المشي الخفيف، والخطة بتبعد عن المسارات الصعبة."),

        // Partners: everyday advice.
        new("Supplier Agency", false, ["photo|picture|صور|تصوير|بصور"],
            "For photos that sell:\n- Shoot in soft morning or evening light.\n- Show real people doing the activity, with their permission.\n- One wide view of the place, one close detail.\n- Keep the camera level and the lens clean.\nAdd them from the offer's page.",
            "عشان صورك تبيع:\n- صوّر بضو الصبح أو العصر الهادي.\n- بيّن ناس حقيقيين وهم بيعملوا النشاط، بعد إذنهم.\n- لقطة واسعة للمكان، ولقطة قريبة للتفاصيل.\n- خلي الكاميرا مستوية والعدسة نظيفة.\nوأضفهم من صفحة العرض."),
        new("Supplier Agency", false, ["late|تاخر|متاخر"],
            "If a guest is late:\n1. Write to them from Messages and ask where they are.\n2. Tell them clearly how long you can wait.\n3. If the booking cannot go ahead, open it and decide with them; a refund is requested from the booking page and the admin decides.",
            "إذا المسافر تأخر:\n1. اكتبله من «الرسائل» واسأله وين صار.\n2. احكيله بوضوح قديش بتقدر تستنى.\n3. وإذا تعذّر تنفيذ الحجز، اتفق معه؛ الاسترداد بينطلب من صفحة الحجز والأدمن بيقرر."),
        new("Supplier Agency", false, ["trust|يثقوا|ثقه"],
            "Trust grows from small things:\n- Describe exactly what is included, and nothing more.\n- Use your own real photos.\n- Answer messages the same day.\n- Sign new bookings quickly.\n- Arrive on time and keep the program you sold.",
            "الثقة بتيجي من إشيا صغيرة:\n- اكتب بالزبط شو مشمول، بدون زيادة.\n- استعمل صورك الحقيقية.\n- رد على الرسائل بنفس اليوم.\n- وقّع الحجوزات الجديدة بسرعة.\n- التزم بالوقت وبالبرنامج اللي بعته."),

        new("Traveler Guest", false, ["visa|فيزا|تاشيره"],
            "It depends on your nationality.\n- Many nationalities can get a visa on arrival; some need one before travelling.\n- The Jordan Pass can cover the visa fee if you stay at least three nights.\nCheck the rules for your passport with a Jordanian embassy before you travel.",
            "بيعتمد على جنسيتك.\n- جنسيات كثيرة بتاخذ الفيزا عند الوصول، وبعضها لازم يطلعها قبل السفر.\n- تذكرة الأردن الموحّدة (Jordan Pass) ممكن تغطي رسوم الفيزا إذا بتقعد ثلاث ليالي أو أكثر.\nتأكد من شروط جوازك من السفارة الأردنية قبل ما تسافر."),
        new("Traveler Guest", false, ["safe|امان|امن"],
            "Jordan is known as a calm and welcoming country, including for solo travelers.\n- Use licensed taxis or ride apps, especially at night.\n- Dress modestly in towns and at religious places.\n- Tell someone your plan before desert or valley trips.\nThe emergency number is 911.",
            "الأردن معروف إنه بلد هادي ومضياف، حتى للي بيسافر لحاله.\n- استعمل تكسي مرخّص أو تطبيقات النقل، خصوصًا بالليل.\n- البس لبس محتشم بالبلدات وأماكن العبادة.\n- احكي لحدا عن خطتك قبل رحلات الصحرا أو الأودية.\nرقم الطوارئ 911."),
        new("Traveler Guest", false, ["wear|clothes|البس|اللبس|لبس"],
            "Dress for walking and for changing weather:\n- Comfortable closed shoes; the ground at old sites is uneven.\n- Light layers, with something warm for the evening.\n- A hat, sunscreen and water.\n- Modest clothes in towns and religious places.",
            "البس للمشي ولجو بيتغيّر:\n- حذاء مريح ومسكّر، لأنه أرض المواقع الأثرية مش مستوية.\n- طبقات خفيفة، ومعك إشي دافي للمسا.\n- قبعة وواقي شمس ومي.\n- لبس محتشم بالبلدات وأماكن العبادة."),
        new("Traveler Guest", false, ["best time|when to visit|time of year|احسن وقت|افضل وقت|اي شهر|اي فصل"],
            "Spring (March to May) and autumn (September to November) are the best seasons.\n- Summer is very hot, especially in Wadi Rum, Petra, Aqaba and the Dead Sea; go early in the day.\n- Winter is mild by the Dead Sea and Aqaba, but desert nights are cold.",
            "أحلى وقت هو الربيع (آذار لأيار) والخريف (أيلول لتشرين الثاني).\n- الصيف حامي كثير، خصوصًا بوادي رم والبتراء والعقبة والبحر الميت، فاطلع بكير.\n- الشتا لطيف عند البحر الميت والعقبة، بس ليالي الصحرا باردة."),
        new("Traveler Guest Host", false, ["منسف|mansaf", "what|شو هو|ما هو|يعني"],
            "Mansaf is Jordan's national dish: lamb cooked in jameed, a dried yogurt, served over rice and thin bread and topped with almonds.\nIt is the dish of welcome at weddings and big gatherings.",
            "المنسف هو الأكلة الوطنية بالأردن: لحم خروف مطبوخ بلبن الجميد، بينحط على رز وخبز شراك وعليه لوز.\nوهو أكلة الضيافة بالأعراس والمناسبات."),
        new("Traveler Guest", false, ["food|dish|eat|اكل|اكله|اكلات", "try|best|اجرب|احسن|ازكي|اشهر"],
            "Start with these:\n- Mansaf, the national dish.\n- Maqluba, rice and vegetables turned over onto the tray.\n- Zarb from Wadi Rum, cooked under the sand.\n- Sayadieh by the sea in Aqaba.\n- Knafeh for something sweet.\nOur Food tells the story of each dish.",
            "بلّش بهدول:\n- المنسف، أكلتنا الوطنية.\n- المقلوبة، رز وخضار بينقلبوا على الصينية.\n- الزرب بوادي رم، بينطبخ تحت الرمل.\n- الصيادية على البحر بالعقبة.\n- الكنافة للحلو.\nوبصفحة «أكلاتنا» حكاية كل طبخة."),
        new("Traveler Guest", false, ["dead sea|البحر الميت", "aqaba|العقبه"],
            "Both are lovely for families, in different ways:\n- The Dead Sea is about an hour from Amman: floating, mud and sunsets, best for a short calm stay. Keep the water away from children's eyes and mouths.\n- Aqaba is about four hours away: sandy beaches, swimming, boats and fish, better for two days or more.",
            "الثنين حلوين للعيلة، كل واحد بطريقته:\n- البحر الميت حوالي ساعة من عمّان: طوفان وطين وغروب، مناسب لقعدة قصيرة وهادية. بس انتبهوا المي ما تيجي بعيون وتم الأولاد.\n- العقبة حوالي أربع ساعات: شواطئ وسباحة وقوارب وسمك، مناسبة ليومين أو أكثر."),
        new("Traveler Guest", false, ["how far|distance|المسافه|قديش بتبعد|كم ساعه", "petra|بترا"],
            "Petra is about 230 km south of Amman, around three hours by car.\nLeave early, and if you can, sleep in Wadi Musa to see the site without rushing.",
            "البتراء بتبعد عن عمّان حوالي 230 كم جنوبًا، يعني تقريبًا ثلاث ساعات بالسيارة.\nاطلع بكير، وإذا بتقدر نام بوادي موسى عشان تشوفها على مهلك."),
        new("Traveler Guest Supplier Agency Host Admin", false, ["weather|الجو|الطقس"],
            "I do not have a live weather feed, so please check a weather service on the day.\nI can help you with places, offers and bookings on Roamly.",
            "ما عندي نشرة جوية مباشرة، فالأحسن تشوف تطبيق الطقس بنفس اليوم.\nوأنا بساعدك بالأماكن والعروض والحجوزات على روملي."),

        new("Traveler Guest Supplier Agency Host Admin", false, ["world cup|football|soccer|president|election|stock|bitcoin|كاس العالم|كره القدم|مباراه|رئيس|انتخابات|بيتكوين|اسهم"],
            "That is outside what I know well. I am here for Jordan, travel and your Roamly account. For example, ask me what to see in Petra.",
            "هاد برا اختصاصي. أنا هون للأردن والسفر وحسابك على روملي. مثلًا اسألني: شو أشوف بالبتراء؟"),

        // Travelers and visitors: how the site works.
        new("Traveler Guest", false, ["money back|refund|استرد|ارجع فلوس|ترجع فلوس|ترجيع"],
            "Yes, for a confirmed and paid booking:\n1. Open the booking from My Trips and press “Request a refund”.\n2. Write the reason and send it.\nThe admin decides, and an approved refund returns the full amount. You can ask until one week after the trip.",
            "آه، للحجز المؤكد والمدفوع:\n1. افتح الحجز من «رحلاتي» واضغط «اطلب استرداد».\n2. اكتب السبب وابعته.\nالأدمن بيقرر، وإذا وافق بيرجعلك المبلغ كامل. وبتقدر تطلب لحد أسبوع بعد الرحلة."),
        new("Traveler Guest", false, ["when|امتي|ايمتي|متي", "pay|ادفع|الدفع"],
            "You pay after both sides sign the agreement.\nSigning and payment must finish within 24 hours of booking, and before 8 in the morning of the visit day; after that the reservation expires and nothing is charged.",
            "بتدفع بعد ما الطرفين يوقّعوا الاتفاقية.\nالتوقيع والدفع لازم يخلصوا خلال 24 ساعة من الحجز، وقبل الساعة 8 الصبح بيوم الزيارة. بعدها بينتهي الحجز وما بينخصم منك إشي."),
        new("Traveler Guest", false, ["how do i pay|how can i pay|كيف بدفع|كيف ادفع|طريقه الدفع"],
            "Open your booking after both sides have signed and press the payment button. You pay once, with JoPACC, and your booking is confirmed with an invoice.",
            "بعد ما الطرفين يوقّعوا، افتح حجزك واضغط زر الدفع. بتدفع مرة وحدة مع جوباك، وبيتأكد حجزك وبتوصلك الفاتورة."),
        new("Traveler", false, ["not confirmed|لسا مش مؤكد|مش مؤكد|ليش ما تاكد"],
            "A booking is confirmed only after three steps:\n1. You sign the agreement.\n2. The supplier or agency signs it.\n3. You pay.\nOpen the booking from My Trips; it shows which step is waiting.",
            "الحجز بيتأكد بس بعد ثلاث خطوات:\n1. توقيعك على الاتفاقية.\n2. توقيع المزوّد أو المكتب.\n3. دفعك.\nافتح الحجز من «رحلاتي» وبيبيّنلك أي خطوة ناقصة."),
        new("Traveler Guest", false, ["contact|message|تواصل|راسل|احكي مع", "supplier|agency|مزود|مكتب"],
            "Press “Message the provider” on the offer or on your booking. All your chats are under Messages in your account menu.",
            "اضغط «راسل المزوّد» من العرض أو من حجزك. وكل محادثاتك بتلاقيها بـ«الرسائل» من قائمة حسابك."),
        new("Traveler Guest", false, ["planner|plan|خطه|مخطط|خطط رحلتي", "more than one|several|multiple|اكثر من مكان|كذا مكان|عده اماكن"],
            "Yes. In Plan my trip choose one place or more. Your plan stays in those places only, and every place gets at least one day.",
            "آه. بصفحة «خطّط رحلتي» اختار مكان أو أكثر. الخطة بتضل بهالأماكن بس، وكل مكان إله يوم على الأقل."),
        new("Traveler Guest", false, ["free|مجاني|مجانا|ببلاش"],
            "Planning and saving itineraries is free, and travelers do not pay a subscription. You pay only when you book a service or package, at the price shown.",
            "التخطيط وحفظ الخطط مجاني، وما في اشتراك للمسافر. الدفع بس لما تحجز خدمة أو باقة، حسب السعر المعروض."),
        new("Traveler Guest", false, ["account|حساب", "plan|خطه"],
            "No account is needed to plan. You sign in only to save the plan, to book or to send a message, and you return to the same step.",
            "لا، التخطيط ما بده حساب. بتسجّل دخول بس لما تحفظ الخطة أو تحجز أو تبعث رسالة، وبترجع لنفس الخطوة."),
        new("Guest Traveler", false, ["join|register|sign up|اسجل|بسجل|انضم", "supplier|agency|host|مزود|مكتب|مضيف"],
            "To join as a supplier, travel agency or local host:\n1. Open Create account and choose your account type.\n2. Fill in your details and confirm your email with the code.\n3. Wait for the admin to approve; you get the decision by email.\n4. Sign in and choose a new password.\nSuppliers and agencies then pay a registration fee and choose a plan. A host pays nothing.",
            "عشان تنضم كمزوّد أو مكتب سياحة أو مضيفة محلية:\n1. افتح «إنشاء حساب» واختار نوع الحساب.\n2. عبّي بياناتك وأكّد بريدك بالرمز.\n3. استنّى موافقة الأدمن، والقرار بيوصلك على البريد.\n4. ادخل وغيّر كلمة المرور.\nبعدها المزوّد والمكتب بيدفعوا رسوم التسجيل وبيختاروا اشتراك. والمضيفة ما بتدفع إشي."),

        // Suppliers and agencies.
        new("Supplier Agency", false, ["roamly|روملي|commission|عمول|نسبه", "take|commission|عمول|بتاخذ|تاخذ|نسبه|نسبتها"],
            "Roamly keeps 20% of each paid booking, and you receive 80%.\nFor example, on 100 JOD you receive 80 JOD. You can see every transfer in Billing and receipts.",
            "روملي بتاخذ 20% من كل حجز مدفوع، وإنت بيوصلك 80%.\nيعني من كل 100 دينار بيوصلك 80 دينار. وكل تحويل بتشوفه بـ«الفواتير والإيصالات»."),
        new("Supplier", false, ["change|edit|اغير|بغير|اعدل|بعدل|تعديل", "price|سعر"],
            "For a published service:\n1. Open My services and choose the service.\n2. Change the price, the description, or the photo or video, then save.\nThe new price is for new bookings only; earlier bookings keep their price.\nOnce booked or agreed with an agency, its name, area and group stay, even if you unpublish it.",
            "للخدمة المنشورة:\n1. افتح «خدماتي» واختار الخدمة.\n2. غيّر السعر أو الوصف أو الصورة والفيديو، واحفظ.\nالسعر الجديد للحجوزات الجديدة بس، والقديمة بتضل على سعرها.\nوإذا الخدمة انحجزت أو صار عليها اتفاق مع مكتب، اسمها ومنطقتها وعددها بيضلوا، حتى لو لغيت نشرها."),
        new("Agency", false, ["change|edit|اغير|بغير|اعدل|بعدل|تعديل", "date|تواريخ|تاريخ|سعر|price"],
            "A published package changes only its description, price, and photo or video; its dates and program stay fixed, so booked travelers are not affected.\nFor new dates, create a new package. A new price is for new bookings only.",
            "الباقة المنشورة بتتغيّر فيها بس الوصف والسعر والصورة أو الفيديو. التواريخ والبرنامج ثابتين عشان اللي حجزوا ما يتأثروا.\nإذا بدك تواريخ جديدة، اعمل باقة جديدة. والسعر الجديد للحجوزات الجديدة بس."),
        new("Supplier Agency", false, ["available soon|متاحه قريبا|متاح قريبا"],
            "“Available soon” means a partner signature is still missing: the hosting agreement with your host, or an activity agreement between agency and supplier.\nOpen the request, and when both sides sign, travelers can book.",
            "«متاحة قريبًا» يعني لسا في توقيع ناقص من الشركاء: اتفاقية الاستضافة مع المضيفة، أو اتفاقية النشاط بين المكتب والمزوّد.\nافتح الطلب، ولما الطرفين يوقّعوا بيقدر المسافر يحجز."),
        new("Agency", false, ["why|ليش|cannot|can't|ما بقدر|مش قادر", "publish|انشر|تنشر|النشر"],
            "Publishing opens when all of these are done:\n- Every day has its place, program, transport and hotel for the night.\n- Every supplier activity is priced, agreed and signed by both sides, or removed.\n- Your registration fee is paid and your plan is active.\nOpen the package; it shows what is still missing.",
            "النشر بيفتح لما يكتمل كل هاد:\n- كل يوم فيه المكان والبرنامج والنقل وفندق الليلة.\n- كل نشاط من مزوّد متسعّر وموافق عليه وموقّع من الطرفين، أو تشيله.\n- رسوم التسجيل مدفوعة واشتراكك فعّال.\nافتح الباقة، وبيبيّنلك شو ناقص."),
        new("Agency", false, ["traveler|مسافر", "change|تعديل|يعدل|يغير"],
            "To answer a change request:\n1. Open Package change requests and the traveler's request.\n2. Enter the new program, dates and group total.\n3. Send the offer. When the traveler accepts it, signing and payment follow.",
            "عشان ترد على طلب تعديل:\n1. افتح «طلبات تعديل الباقات» وطلب المسافر.\n2. اكتب البرنامج الجديد والتواريخ وسعر المجموعة.\n3. ابعت العرض. ولما المسافر يوافق، بيمشي التوقيع والدفع."),
        new("Supplier Agency Admin", false, ["traveler|مسافر|حدا", "refund|money back|استرد|فلوس"],
            "A confirmed booking that cannot go ahead has one path:\n1. The traveler or the provider requests a refund from the booking.\n2. The admin approves or declines.\n3. If approved, the booking is cancelled, the full amount returns to the traveler and the transfers are reversed.",
            "الحجز المؤكد اللي ما بيقدر يتنفّذ إله طريق واحد:\n1. المسافر أو مقدّم الخدمة بيطلب استرداد من صفحة الحجز.\n2. الأدمن بيوافق أو بيرفض.\n3. إذا وافق، الحجز بينلغي والمبلغ كامل بيرجع للمسافر والتحويلات بتنعكس."),

        new("Agency", false, ["idea|افكار|فكره", "package|باق"],
            "Ideas that travel well:\n- Two calm days: Madaba, Mount Nebo and a Dead Sea sunset.\n- Petra and a night under the stars in Wadi Rum.\n- The green north: Ajloun, a village lunch and Umm Qais at sunset.\nStart one in My packages, and add a supplier's activity to make it special.",
            "أفكار بتنحب:\n- يومين هاديين: مادبا وجبل نيبو وغروب على البحر الميت.\n- البتراء وليلة تحت نجوم وادي رم.\n- الشمال الأخضر: عجلون وغدا قروي وغروب بأم قيس.\nبلّش وحدة من «باقاتي»، وأضف نشاط من مزوّد عشان تتميّز."),

        // Local hosts.
        new("Host", false, ["pay|ادفع|بدفع|رسوم|عمول|اشتراك", "roamly|روملي|anything|اشي|fee"],
            "No. You pay nothing to Roamly, and you receive your full fee.",
            "لا، ما بتدفعي إشي لروملي، وأجرك بيوصلك كامل."),
        new("Host", false, ["when|امتي|ايمتي|متي", "money|paid|فلوس|مصاري|اجري"],
            "Your fee is recorded for you when a traveler pays for the experience with your dish. You see every transfer in My earnings.",
            "أجرك بيتسجّل إلك لما المسافر يدفع ثمن التجربة اللي فيها أكلتك. وكل تحويل بتشوفيه بـ«أرباحي»."),
        new("Host", false, ["traveler|مسافر|الضيف|الضيوف", "talk|contact|chat|احكي|اتواصل|اراسل"],
            "You deal only with the supplier. Write your question in the chat of the request, and the supplier takes care of the guests.",
            "تعاملك مع المزوّد بس. اكتبي سؤالك بمحادثة الطلب، والمزوّد هو اللي بيتابع مع الضيوف."),
        new("Host", false, ["cannot|can't|ما بقدر|مش قادره|ما اقدر", "host|day|ستقبل|اليوم|الموعد"],
            "If you have not accepted yet: open the request, press “No, I cannot this time” and choose the reason.\nIf you already accepted: write to the supplier in the request's chat as soon as possible.",
            "إذا لسه ما وافقتي: افتحي الطلب واضغطي «لا، ما بقدر هالمرة» واختاري السبب.\nوإذا وافقتي من قبل: اكتبي للمزوّد بمحادثة الطلب بأسرع وقت."),
        new("Host", false, ["منسف|mansaf", "8|ثمان|how much|قديش|كم"],
            "For about 8 guests:\n- 3 kg of lamb with bone.\n- 1.5 kg of rice.\n- 3 jameed balls, or about 2 litres of ready jameed.\n- Shrak bread, almonds and ghee.\nAdjust it to your family's recipe.",
            "لحوالي 8 أشخاص:\n- 3 كيلو لحم بعظمه.\n- كيلو ونص رز.\n- 3 حبات جميد، أو حوالي لترين جميد جاهز.\n- خبز شراك ولوز وسمنة.\nوعدّليها على وصفة بيتك."),
        new("Host", false, ["vegetarian|نباتي|ما بياكل لحم|بدون لحم"],
            "Lovely choices without meat:\n- Mujaddara with yogurt and salad.\n- Maqluba with cauliflower and eggplant.\n- Vine leaves stuffed with rice and vegetables.\nUse vegetable broth, and ask the guest about dairy.",
            "أكلات طيبة بدون لحم:\n- مجدّرة مع لبن وسلطة.\n- مقلوبة زهرة وباذنجان.\n- ورق دوالي محشي رز وخضرة.\nاطبخي بمرقة خضار، واسألي الضيف إذا بياكل اللبن."),
        new("Host", false, ["welcome|ستقبل", "foreign|guest|اجانب|ضيوف"],
            "Simple things make guests happy:\n- Welcome them with a smile and coffee or tea.\n- Tell them the name of the dish and its story.\n- Ask about allergies before cooking.\n- Show them how we eat it, and let them try.",
            "الإشيا البسيطة بتفرّح الضيف:\n- استقبليهم بابتسامة وقهوة أو شاي.\n- احكيلهم اسم الأكلة وحكايتها.\n- اسألي عن الحساسية قبل الطبخ.\n- ورجيهم كيف بناكلها وخليهم يجربوا."),

        new("Host", false, ["sweet|dessert|حلو"],
            "After maqluba, something light:\n- Muhallabia, milk pudding with rose water.\n- Basbousa, semolina cake.\n- Fresh fruit with mint tea.\nAsk about nuts and milk allergies first.",
            "بعد المقلوبة إشي خفيف:\n- مهلبية بماء الورد.\n- هريسة.\n- فواكه طازة مع شاي بالنعنع.\nوقبلها اسألي عن حساسية المكسرات والحليب."),
        new("Host", false, ["nervous|afraid|worried|متوتر|خايفه|قلقانه"],
            "That is natural, and your food will speak for you.\n- Prepare what you can the day before.\n- Cook a dish you know by heart.\n- Ask the supplier how many guests and any allergy.\nSmile, and welcome them like your own family.",
            "طبيعي تتوتري، وأكلك بيحكي عنك.\n- جهّزي اللي بتقدري عليه من قبل بيوم.\n- اطبخي أكلة حافظتيها عن ظهر قلب.\n- اسألي المزوّد عن عدد الضيوف وإذا في حساسية.\nابتسمي واستقبليهم متل أهل بيتك."),

        // Admin.
        new("Admin", false, ["message|رساله|ابعث|ابعت|اراسل", "supplier|agency|host|applicant|مزود|مكتب|مضيف|صاحب"],
            "Open Accounts and approvals, choose the account, then open “Application messages”. Your message stays on that account.",
            "افتح «الحسابات والموافقات»، اختار الحساب، وبعدها «رسائل طلب التسجيل». رسالتك بتنحفظ على نفس الحساب."),
        new("Admin", false, ["approve|وافق|اوافق", "refund|استرداد"],
            "When you approve a refund:\n- The booking is cancelled.\n- The full amount goes back to the traveler.\n- The transfers to the providers are reversed.\n- A refund receipt is issued.",
            "لما توافق على الاسترداد:\n- الحجز بينلغي.\n- المبلغ كامل بيرجع للمسافر.\n- تحويلات مقدّمي الخدمة بتنعكس.\n- وبيطلع إيصال استرداد."),

        // Ready texts to send.
        new("Supplier Agency", true, ["thank|شكر"],
            "Hello,\nThank you for joining us. It was a pleasure to have you, and we hope you carry home good memories of Jordan.\nIf you have a moment, tell us what you enjoyed and what we can do better.\nWe hope to welcome you again.",
            "مرحبًا،\nشكرًا لأنك كنت معنا. انبسطنا فيك، وبنتمنى تكون حملت معك ذكريات حلوة من الأردن.\nإذا عندك دقيقة، احكيلنا شو أكثر إشي عجبك وشو بنقدر نحسّن.\nبنتمنى نشوفك مرة ثانية."),
        new("Admin", true, ["approv|accept|welcome|قبول|موافقه|ترحيب"],
            "Hello,\nWelcome to Roamly! Your application has been approved.\n1. Sign in and choose a new password.\n2. Suppliers and agencies: pay the registration fee and choose a plan.\n3. Then add what you offer. Local hosts simply complete their profile.\nThe Roamly team",
            "مرحبًا،\nأهلًا فيك بروملي! تمت الموافقة على طلبك.\n1. ادخل واختار كلمة مرور جديدة.\n2. المزوّد والمكتب: ادفع رسوم التسجيل واختار اشتراك.\n3. بعدها أضف عروضك. والمضيفة بس بتكمّل ملفها.\nفريق روملي"),
        new("Supplier Agency", true, ["apolog|اعتذار|اعتذر", "weather|الجو|الطقس|cancel|لغي|الغاء|لغى"],
            "Hello,\nWe are truly sorry: the weather does not allow us to run your trip safely.\nYou can request a full refund from your booking page, or write to us to arrange another day.\nThank you for your understanding, and we hope to welcome you soon.",
            "مرحبًا،\nبنعتذر منكم من قلبنا، الجو ما بيسمح ننفّذ رحلتكم بأمان.\nبتقدروا تطلبوا استرداد المبلغ كامل من صفحة الحجز، أو تكتبولنا عشان نرتّب يوم ثاني.\nشكرًا لتفهّمكم، وبنتمنى نستقبلكم قريبًا."),
        new("Supplier Agency", true, ["price|expensive|سعر|غالي"],
            "Hello, and thank you for your message.\nWe understand that price matters. Everything included is written on the offer page, so you can see what you get for it.\nIf you tell us your group size and what matters most to you, we will be happy to suggest the option that suits you.",
            "مرحبًا، وشكرًا على رسالتك.\nبنقدّر إنه السعر مهم. كل اللي بيشمله العرض مكتوب بصفحته، عشان تشوف شو بتاخذ مقابله.\nإذا بتحكيلنا عدد مجموعتك وشو أهم إشي إلك، بنقترح عليك الخيار اللي بيناسبك."),
        new("Admin", true, ["reject|رفض", "licen|رخص"],
            "Hello,\nThank you for applying to join Roamly. We could not approve your application because the business licence you sent has expired.\nPlease renew it, then contact us with the valid copy.\nThe Roamly team",
            "مرحبًا،\nشكرًا لاهتمامك بالانضمام لروملي. ما قدرنا نوافق على طلبك لأنه رخصة المهن المرفقة منتهية.\nلو سمحت جدّدها وتواصل معنا بالنسخة السارية.\nفريق روملي")
    ];

    public static string? Find(string role, string question, bool arabic)
    {
        var q = RoleAnswers.Normalize(question);
        if (Courtesy(role, q, arabic) is { } courtesy) return courtesy;
        var writing = WritingWords.Any(word => Says(q, word));
        var found = Entries.FirstOrDefault(entry => entry.Writing == writing && entry.Who.Split(' ').Contains(role) &&
            entry.When.All(group => group.Split('|').Any(word => Says(q, word))));
        return found is null ? null : arabic ? found.Ar : found.En;
    }

    // An English word must start a word, and a short one must be the whole word, so "pet" is never read inside "Petra".
    // Arabic joins its prefixes to the word, so it is looked for anywhere.
    internal static bool Says(string text, string word)
    {
        var wanted = RoleAnswers.Normalize(word);
        return wanted[0] > 'z' ? text.Contains(wanted, StringComparison.Ordinal)
            : Regex.IsMatch(text, $@"\b{Regex.Escape(wanted)}" + (wanted.Length <= 4 ? @"s?\b" : ""));
    }

    private static string? Courtesy(string role, string q, bool arabic)
    {
        var bare = q.Trim(' ', '.', '!', '?', '؟', '،', ',');
        if (bare is "hi" or "hello" or "hey" or "good morning" or "good evening" or "مرحبا" or "مرحبه" or "اهلا" or "هلا" or "السلام عليكم" or "صباح الخير" or "مسا الخير" or "مساء الخير")
            return (role, arabic) switch
            {
                ("Host", true) => "أهلًا فيكي! اسأليني عن طلباتك وضيوفك وأجرك، أو عن الطبخ.",
                ("Host", false) => "Hello! Ask me about your requests, guests and fee, or about cooking.",
                ("Supplier", true) => "أهلًا فيك! بساعدك بخدماتك وحجوزاتك وطلباتك، وبكتبلك نصوص وردود. شو بدك؟",
                ("Supplier", false) => "Hello! I can help with your services, bookings and requests, and write texts and replies. What do you need?",
                ("Agency", true) => "أهلًا فيك! بساعدك بباقاتك وحجوزاتك، وبكتبلك نصوص وردود. شو بدك؟",
                ("Agency", false) => "Hello! I can help with your packages and reservations, and write texts and replies. What do you need?",
                ("Admin", true) => "أهلًا! بقدر ألخّصلك المنصة، وأكتبلك رسائل القرارات. شو بدك؟",
                ("Admin", false) => "Hello! I can summarise the platform and draft decision messages. What do you need?",
                (_, true) => "أهلًا فيك بروملي! اسألني عن الأماكن والعروض، أو عن خطتك وحجزك. وين حابب تروح؟",
                _ => "Welcome to Roamly! Ask me about places and offers, or about your plan and booking. Where would you like to go?"
            };
        if (bare.Length <= 30 && new[] { "thank", "thanks", "شكرا", "يسلمو", "مشكور", "يعطيك العافيه" }.Any(word => bare.Contains(word, StringComparison.Ordinal)))
            return arabic ? role == "Host" ? "على راسي! أنا هون إذا احتجتي إشي." : "العفو! أنا هون إذا احتجت إشي ثاني."
                : "You are welcome! I am here if you need anything else.";
        return null;
    }
}
