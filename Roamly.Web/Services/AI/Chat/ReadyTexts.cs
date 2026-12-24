namespace Roamly.Web.Services.AI;

/// <summary>Reviewed answers for the requests each role makes most, ready to send. They are written by people, so they never invent a fact.</summary>
public static class ReadyTexts
{
    public static string? Find(string role, string question, bool arabic)
    {
        var q = RoleAnswers.Normalize(question);
        bool Has(params string[] words) => words.Any(word => q.Contains(word, StringComparison.Ordinal));
        var writes = Has("write", "draft", "reply", "message", "اكتب", "صيغ", "رساله", "رد ");
        // Food allergies are about safety: the same careful answer for everyone, never a guess about a dish.
        if (role is "Host" or "Supplier" && Has("allerg", "حساسي"))
            return role == "Host"
                ? arabic ? "سلامة الضيف أول إشي:\n1. اسألي الضيف شو بالضبط ممنوع عليه.\n2. اقرئي مكوّنات كل إشي جاهز بتستعمليه، حتى الزيت والبهارات.\n3. اطبخي طبق مكوّناته قليلة وبتعرفيها كلها.\n4. استعملي أواني نظيفة ما لمست الإشي الممنوع.\nإذا مش متأكدة من أي مكوّن، لا تقدّميه، واكتبي للمزوّد."
                    : "The guest's safety comes first:\n1. Ask the guest exactly what they cannot eat.\n2. Read the ingredients of everything ready-made you use, even oil and spices.\n3. Cook a dish with few ingredients that you know well.\n4. Use clean pots that did not touch that food.\nIf you are not sure about an ingredient, do not serve it, and write to the supplier."
                : arabic ? "قبل ما تأكد للمسافر:\n1. اسأله شو بالضبط ممنوع عليه.\n2. ابعت السؤال للمضيفة أو لمقدّم الأكل، واستنّى جواب مكتوب.\n3. إذا الجواب مش أكيد، احكيها للمسافر بصراحة قبل ما يحجز."
                    : "Before you confirm to the traveler:\n1. Ask exactly what they cannot eat.\n2. Send the question to the host or food provider and wait for a written answer.\n3. If the answer is not certain, tell the traveler plainly before they book.";
        return role switch
        {
            "Traveler" when Has("weekend", "ويكند", "يومين") && Has("amman", "عمان") => arabic
                ? "ويكند هادي وقريب من عمّان:\nاليوم الأول: السلط\n- الصبح: امشِ بشوارع البلدة القديمة بين بيوت الحجر الأصفر.\n- الظهر: غدا بلدي على مهلك.\n- العصر: قعدة على إطلالة، وارجع على عمّان.\nاليوم الثاني: مادبا وجبل نيبو والبحر الميت\n- الصبح: شوف خارطة الفسيفساء بمادبا.\n- الظهر: إطلالة جبل نيبو.\n- العصر: استرخِ على البحر الميت وقت الغروب.\nبدك إياها على تواريخك وميزانيتك؟ افتح «خطّط رحلتي»."
                : "A calm weekend near Amman:\nDay 1: As-Salt\n- Morning: walk the old town between its yellow stone houses.\n- Midday: a slow local lunch.\n- Afternoon: sit at a viewpoint, then return to Amman.\nDay 2: Madaba, Mount Nebo and the Dead Sea\n- Morning: see the mosaic map in Madaba.\n- Midday: the view from Mount Nebo.\n- Afternoon: relax by the Dead Sea at sunset.\nWant it for your own dates and budget? Open Plan my trip.",
            "Traveler" when Has("3 day", "three day", "3-day", "three-day", "3 ايام", "٣ ايام", "ثلاث ايام", "ثلاثه ايام", "تلات ايام") && !Has("package", "باق") => arabic
                ? "ثلاث أيام بتشوف فيهم أجمل الأردن:\nاليوم الأول: جرش وعمّان\n- الصبح: شارع الأعمدة والساحة البيضاوية بجرش.\n- العصر: جبل القلعة ووسط البلد بعمّان.\nاليوم الثاني: البتراء\n- اطلع بكير، وامشِ عبر السيق للخزنة.\n- نام بوادي موسى عشان ترتاح.\nاليوم الثالث: وادي رم\n- جولة جيب بين الجبال، وغروب بالصحراء.\nبدك إياها على تواريخك واهتماماتك؟ افتح «خطّط رحلتي»."
                : "Three days with the best of Jordan:\nDay 1: Jerash and Amman\n- Morning: the colonnaded street and Oval Forum in Jerash.\n- Afternoon: the Citadel and downtown Amman.\nDay 2: Petra\n- Leave early and walk the Siq to the Treasury.\n- Sleep in Wadi Musa to rest.\nDay 3: Wadi Rum\n- A jeep tour between the mountains and a desert sunset.\nWant it for your own dates and interests? Open Plan my trip.",
            "Supplier" when writes && Has("child", "kids", "اطفال", "اولاد") => arabic
                ? "أهلًا وسهلًا فيك وبعيلتك!\nيسعدنا نستقبل الأطفال معكم. عشان نتأكد إن التجربة مناسبة إلهم، احكيلنا أعمارهم، وإذا في حدا بيحتاج عربة أو وقت راحة.\nوبنرجعلك بكل التفاصيل قبل ما تحجز."
                : "Hello, and welcome to you and your family!\nWe would love to have your children with you. To make sure the experience suits them, please tell us their ages, and whether anyone needs a stroller or extra rest time.\nWe will come back to you with every detail before you book.",
            "Agency" when writes && Has("welcome", "ترحيب") => arabic
                ? "أهلًا وسهلًا فيكم!\nحجزكم معنا مؤكد، ومبسوطين إنكم رح تكتشفوا الأردن معنا.\nبتلاقوا البرنامج يوم بيوم ومكان الانطلاق بصفحة حجزكم على روملي. جهّزوا حذاء مريح ومي وهوية.\nوإذا عندكم أي سؤال قبل الرحلة، اكتبولنا بأي وقت. بنشوفكم قريب!"
                : "Welcome!\nYour booking with us is confirmed, and we are happy to explore Jordan with you.\nYou will find the day-by-day program and the pickup point on your booking page in Roamly. Bring comfortable shoes, water and your ID.\nIf you have any question before the trip, write to us at any time. See you soon!",
            "Admin" when writes && Has("applicant", "application", "more information", "clarif", "توضيح", "صاحب طلب") => arabic
                ? "مرحبًا،\nشكرًا لانضمامك إلى روملي. راجعنا طلبك، وبقي عنا توضيح بسيط قبل ما نكمّل.\nلو سمحت راجع بياناتك ومستنداتك، وابعتلنا المعلومات الناقصة برد على هالرسالة.\nأول ما توصلنا، بنكمّل مراجعة طلبك وبنخبرك بالقرار على البريد.\nفريق روملي"
                : "Hello,\nThank you for applying to join Roamly. We reviewed your application and need one clarification before we continue.\nPlease check your details and documents, and send us the missing information by replying to this message.\nOnce we receive it, we will finish the review and email you the decision.\nThe Roamly team",
            _ when role == "Host" && writes && Has("supplier", "مزود") => arabic
                ? "يعطيك العافية، وشكرًا على ثقتك.\nوصلني طلبك، وبدي أتأكد من الموعد وعدد الضيوف، وإذا في حدا عنده حساسية من أي أكل.\nأهلًا وسهلًا فيكم ببيتي."
                : "Hello, and thank you for your trust.\nI received your request. Please confirm the time and number of guests, and tell me if anyone has a food allergy.\nYou are all welcome in my home.",
            _ => null
        };
    }
}
