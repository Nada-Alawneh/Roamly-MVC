namespace Roamly.Web.Services.Itineraries;

// Real places and activities the trip planner may suggest. Nothing outside this list is ever suggested as a stop.
// Descriptions leave out prices and opening hours, because those change.
public static class JordanStops
{
    public const short Nature = 1, Food = 2, Culture = 3;

    public sealed record Area(string Id, string English, string Arabic, string Image);

    // Times lists the parts of the day that suit the stop, best first: M morning, D midday, A afternoon, E evening.
    // After names a stop that has to come first, such as the Siq before anything deeper inside Petra.
    public sealed record Stop(string Id, string Area, string English, string Arabic, string Details, string DetailsArabic,
        short[] Interests, string Times, int Priority, bool Demanding = false, bool Water = false,
        string? After = null);

    public static IReadOnlyList<Area> Areas { get; } =
    [
        new("amman", "Amman", "عمّان", "amman.jpg"),
        new("salt", "As-Salt", "السلط", "salt.jpg"),
        new("jerash", "Jerash", "جرش", "jerash.jpg"),
        new("ajloun", "Ajloun", "عجلون", "ajloun.jpg"),
        new("irbid", "Irbid", "إربد", "irbid.jpg"),
        new("umm-qais", "Umm Qais", "أم قيس", "umm-qais.jpg"),
        new("pella", "Pella", "طبقة فحل", "pella-editorial.webp"),
        new("madaba", "Madaba and Mount Nebo", "مادبا وجبل نيبو", "madaba.jpg"),
        new("dead-sea", "The Dead Sea", "البحر الميت", "dead-sea.jpg"),
        new("karak", "Karak", "الكرك", "karak.jpg"),
        new("dana", "Dana", "ضانا", "dana.jpg"),
        new("petra", "Petra", "البتراء", "petra.jpg"),
        new("wadi-rum", "Wadi Rum", "وادي رم", "wadi-rum.jpg"),
        new("aqaba", "Aqaba", "العقبة", "aqaba.jpg"),
        new("azraq", "Azraq", "الأزرق", "azraq-editorial.webp")
    ];

    // Spellings a traveler may use for each area in a note, already without Arabic marks or hamzas.
    private static readonly Dictionary<string, string[]> Spellings = new()
    {
        ["amman"] = ["amman", "عمان"], ["salt"] = ["as-salt", "al-salt", "salt", "السلط"], ["jerash"] = ["jerash", "جرش"],
        ["ajloun"] = ["ajloun", "ajlun", "عجلون"], ["irbid"] = ["irbid", "اربد"], ["umm-qais"] = ["umm qais", "um qais", "ام قيس"],
        ["pella"] = ["pella", "طبقة فحل"], ["madaba"] = ["madaba", "nebo", "مادبا", "نيبو"], ["dead-sea"] = ["dead sea", "البحر الميت"],
        ["karak"] = ["karak", "kerak", "الكرك"], ["dana"] = ["dana", "ضانا"], ["petra"] = ["petra", "wadi musa", "بترا", "وادي موسى"],
        ["wadi-rum"] = ["wadi rum", "وادي رم"], ["aqaba"] = ["aqaba", "عقبة"], ["azraq"] = ["azraq", "الازرق"]
    };

    public static string[] NamedIn(string? note)
    {
        if (string.IsNullOrWhiteSpace(note)) return [];
        var text = string.Concat(note.ToLowerInvariant().Where(c => c is not (>= '\u064B' and <= '\u0652') && c != '\u0640'))
            .Replace('أ', 'ا').Replace('إ', 'ا').Replace('آ', 'ا');
        return Spellings.Where(row => row.Value.Any(name => name[0] > 'z' ? text.Contains(name)
            : System.Text.RegularExpressions.Regex.IsMatch(text, $@"\b{name}\b"))).Select(row => row.Key).ToArray();
    }

    public static IReadOnlyList<Stop> All { get; } =
    [
        new("amman-citadel", "amman", "Amman Citadel", "جبل القلعة", "See the Temple of Hercules and the Umayyad Palace, with a wide view over the old city.", "شوف معبد هرقل والقصر الأموي، مع إطلالة واسعة على المدينة القديمة.", [Culture], "MA", 9),
        new("amman-theatre", "amman", "Roman Theatre", "المدرج الروماني", "Climb the stone rows of the theatre in the heart of downtown Amman.", "اطلع على مدرجات الحجر بقلب وسط البلد.", [Culture], "DMA", 8),
        new("amman-downtown-food", "amman", "Downtown food walk", "جولة أكل بوسط البلد", "Try hummus, falafel and knafeh between the old market streets.", "جرّب الحمص والفلافل والكنافة بين شوارع السوق القديم.", [Food, Culture], "EDA", 8),
        new("amman-museum", "amman", "The Jordan Museum", "متحف الأردن", "Follow Jordan's story from early settlements onward, including the Ain Ghazal statues.", "تابع حكاية الأردن من أول التجمعات السكانية، ومنها تماثيل عين غزال.", [Culture], "ADM", 7),
        new("amman-rainbow", "amman", "Rainbow Street and Jabal Amman", "شارع الرينبو وجبل عمّان", "Walk past old houses, small shops and cafés.", "تمشّى بين البيوت القديمة والمحلات الصغيرة والمقاهي.", [Food, Culture], "EA", 6),
        new("amman-weibdeh", "amman", "Jabal Al-Weibdeh galleries", "معارض جبل اللويبدة", "Explore a quiet hill known for its art spaces and cafés.", "اكتشف جبل هادي معروف بالمساحات الفنية والمقاهي.", [Culture], "AED", 5),
        new("amman-iraq-al-amir", "amman", "Iraq Al-Amir and Qasr Al-Abd", "عراق الأمير وقصر العبد", "Visit the Hellenistic palace in a green valley west of Amman.", "زور القصر الهلنستي بوادي أخضر غرب عمّان.", [Culture, Nature], "MD", 5),

        new("salt-hammam", "salt", "Hammam Street market", "سوق شارع الحمّام", "Walk the old market lane between yellow-stone buildings.", "تمشّى بالسوق القديم بين مباني الحجر الأصفر.", [Culture, Food], "MD", 9),
        new("salt-museum", "salt", "Abu Jaber House museum", "متحف بيت أبو جابر", "Step inside a merchant's house that now tells the story of the city.", "ادخل بيت تجّار قديم صار اليوم يحكي حكاية المدينة.", [Culture], "DMA", 8),
        new("salt-steps", "salt", "Hillside stairs and viewpoints", "أدراج السلط وإطلالاتها", "Take the stairs between the old neighbourhoods for a view of the whole town.", "اطلع الأدراج بين الحارات القديمة وشوف البلد كلها من فوق.", [Culture, Nature], "AE", 6, true),
        new("salt-lunch", "salt", "Home-style meal in As-Salt", "أكلة بلدية بالسلط", "Sit down to local dishes in the old town.", "اقعد على أكل بلدي بالبلدة القديمة.", [Food], "DE", 6),

        new("jerash-ruins", "jerash", "Jerash archaeological site", "مدينة جرش الأثرية", "Enter by Hadrian's Arch and follow the Oval Plaza and the colonnaded street.", "ادخل من قوس هادريان وامشِ للساحة البيضاوية وشارع الأعمدة.", [Culture], "MA", 9),
        new("jerash-temples", "jerash", "Temple of Artemis and the theatres", "معبد أرتميس والمسارح", "Give the upper part of the site its own visit, away from the main street.", "خصّص وقت للجزء العلوي من الموقع، بعيد عن الشارع الرئيسي.", [Culture], "DAM", 8, After: "jerash-ruins"),
        new("jerash-dibbeen", "jerash", "Dibbeen Forest", "غابات دبين", "Walk in the shade of pine and oak trees south of Jerash.", "امشِ بظل الصنوبر والبلوط جنوب جرش.", [Nature], "AM", 6),
        new("jerash-lunch", "jerash", "Traditional meal near the ruins", "أكلة تقليدية قريب من الآثار", "Take a break for grilled dishes, fresh bread and mezze.", "ارتاح مع المشاوي والخبز الطازة والمقبلات.", [Food], "DE", 6),

        new("ajloun-castle", "ajloun", "Ajloun Castle", "قلعة عجلون", "Explore the Ayyubid castle and look out over the hills and valleys.", "استكشف القلعة الأيوبية وشوف الجبال والوديان من فوق.", [Culture], "MA", 9),
        new("ajloun-reserve", "ajloun", "Ajloun Forest Reserve trails", "مسارات محمية غابات عجلون", "Choose a marked trail through evergreen oak forest.", "اختار مسار معلّم بين أشجار البلوط الدائمة الخضرة.", [Nature], "AM", 9),
        new("ajloun-orjan", "ajloun", "Orjan and Rasoun workshops", "ورش عرجان وراسون", "Meet local makers of soap and other traditional crafts.", "تعرّف على أهل المنطقة وصناعة الصابون وحرف تقليدية ثانية.", [Culture, Food], "DA", 7),
        new("ajloun-mar-elias", "ajloun", "Mar Elias", "مار إلياس", "Visit the hilltop church remains linked to the Prophet Elijah.", "زور بقايا الكنيسة على التلة المرتبطة بالنبي إلياس.", [Culture, Nature], "MA", 5),
        new("ajloun-dinner", "ajloun", "Village meal in the hills", "أكلة قروية بين الجبال", "End the day with local olive oil, bread and seasonal dishes.", "اختم اليوم بزيت الزيتون البلدي والخبز وأكل الموسم.", [Food], "ED", 5),

        new("irbid-saraya", "irbid", "Dar Al-Saraya Museum", "متحف دار السرايا", "See archaeological finds inside an Ottoman building in the old centre.", "شوف القطع الأثرية داخل مبنى عثماني بوسط إربد القديم.", [Culture], "MD", 8),
        new("irbid-market", "irbid", "Downtown Irbid market", "سوق وسط إربد", "Wander the shopfronts and stop for coffee and sweets.", "تمشّى بين المحلات ووقّف على قهوة وحلو.", [Food, Culture], "DAE", 7),
        new("irbid-beit-ras", "irbid", "Beit Ras (ancient Capitolias)", "بيت راس (كابيتولياس)", "Visit the site of a Decapolis city just north of Irbid.", "زور موقع مدينة من مدن الديكابولس شمال إربد.", [Culture], "AM", 5),
        new("irbid-dinner", "irbid", "Northern dinner", "عشا شمالي", "Try northern dishes such as makmoura.", "جرّب أكلات الشمال مثل المكمورة.", [Food], "E", 6),

        new("umm-qais-gadara", "umm-qais", "Ancient Gadara", "آثار جدارا", "Walk among the theatre, the basilica terrace and black basalt streets.", "امشِ بين المسرح وساحة البازيليكا وشوارع البازلت الأسود.", [Culture], "MA", 9),
        new("umm-qais-view", "umm-qais", "Viewpoint over Lake Tiberias", "إطلالة بحيرة طبريا", "Look towards the lake, the Golan Heights and the Yarmouk valley.", "شوف البحيرة ومرتفعات الجولان ووادي اليرموك.", [Nature, Culture], "EA", 8),
        new("umm-qais-village", "umm-qais", "Ottoman village", "القرية العثمانية", "See the old stone houses built beside the ruins.", "شوف بيوت الحجر القديمة اللي انبنت جنب الآثار.", [Culture], "DA", 6),
        new("umm-qais-breakfast", "umm-qais", "Countryside meal", "أكلة ريفية", "Taste local bread, olive oil and cheese in the village.", "ذوق الخبز والزيت والجبنة البلدية بالقرية.", [Food], "DM", 6),
        new("umm-qais-yarmouk", "umm-qais", "Yarmouk Forest Reserve walk", "مشي بمحمية غابات اليرموك", "Walk through oak woodland near the northern border.", "امشِ بين أشجار البلوط قريب من الحدود الشمالية.", [Nature], "MA", 6, true),

        new("pella-ruins", "pella", "Pella archaeological site", "آثار طبقة فحل", "See Roman, Byzantine and Islamic remains layered in one valley.", "شوف آثار رومانية وبيزنطية وإسلامية بوادي واحد.", [Culture], "MA", 9),
        new("pella-valley", "pella", "Jordan Valley viewpoint", "إطلالة غور الأردن", "Pause above the ruins for a view across the valley.", "وقّف فوق الآثار وشوف الغور قدامك.", [Nature, Culture], "AE", 7),
        new("pella-farm-lunch", "pella", "Jordan Valley farm produce", "خيرات مزارع الغور", "Look for seasonal fruit and vegetables from the valley farms.", "دوّر على فواكه وخضار الموسم من مزارع الغور.", [Food], "DA", 5),

        new("madaba-map", "madaba", "Church of Saint George", "كنيسة القديس جورج", "See the Byzantine mosaic map of the Holy Land.", "شوف خريطة الفسيفساء البيزنطية للأراضي المقدسة.", [Culture], "MD", 9),
        new("madaba-nebo", "madaba", "Mount Nebo", "جبل نيبو", "Visit the memorial church and look towards the Jordan Valley.", "زور الكنيسة التذكارية وشوف غور الأردن من فوق.", [Culture, Nature], "AM", 9),
        new("madaba-park", "madaba", "Madaba Archaeological Park", "حديقة مادبا الأثرية", "Walk past Roman paving and detailed floor mosaics.", "امشِ على الرصف الروماني وشوف أرضيات الفسيفساء.", [Culture], "DA", 7),
        new("madaba-mosaic", "madaba", "Mosaic workshop", "ورشة فسيفساء", "Watch how small stones become a picture and ask about the craft.", "شوف كيف الحجارة الصغيرة بتصير لوحة واسأل عن الحرفة.", [Culture], "AD", 6),
        new("madaba-dinner", "madaba", "Dinner in Madaba", "عشا بمادبا", "Share mezze and local dishes near the old centre.", "تشارك المقبلات والأكل البلدي قريب من البلدة القديمة.", [Food], "ED", 6),
        new("madaba-umm-ar-rasas", "madaba", "Umm Ar-Rasas", "أم الرصاص", "See the mosaic floor of the Church of Saint Stephen at this UNESCO site.", "شوف فسيفساء كنيسة القديس ستيفان بموقع مسجّل باليونسكو.", [Culture], "MA", 6),

        new("dead-sea-float", "dead-sea", "Float in the Dead Sea", "العوم بالبحر الميت", "Float in the salty water from a beach with fresh showers. Keep the water away from your eyes.", "عوم بالمي المالحة من شاطئ فيه شاورات. ابعد المي عن عيونك.", [Nature], "AM", 9, false, true),
        new("dead-sea-baptism", "dead-sea", "Baptism Site (Al-Maghtas)", "موقع المعمودية (المغطس)", "Visit the UNESCO site by the Jordan River with the site shuttle.", "زور موقع اليونسكو جنب نهر الأردن بباص الموقع.", [Culture], "MD", 8),
        new("dead-sea-sunset", "dead-sea", "Dead Sea sunset", "غروب البحر الميت", "Stop at a viewpoint and watch the sun go down over the water.", "وقّف عند إطلالة وشوف الشمس وهي بتغيب فوق المي.", [Nature], "E", 7),
        new("dead-sea-panorama", "dead-sea", "Panoramic viewpoint and Dead Sea Museum", "بانوراما ومتحف البحر الميت", "Learn how the lake formed and see it from above.", "اعرف كيف تكوّن البحر الميت وشوفه من فوق.", [Culture, Nature], "DA", 6),
        new("dead-sea-mujib", "dead-sea", "Wadi Mujib", "وادي الموجب", "Walk through the gorge in the water, in season and with the reserve's guidance.", "امشِ بالوادي داخل المي، بالموسم وحسب تعليمات المحمية.", [Nature], "MD", 7, true, true),

        new("karak-castle", "karak", "Karak Castle", "قلعة الكرك", "Explore the vaulted halls and passages of the Crusader castle.", "استكشف القاعات والممرات المعقودة بالقلعة الصليبية.", [Culture], "MA", 9),
        new("karak-mansaf", "karak", "Mansaf in Karak", "منسف كركي", "Try Jordan's national dish in a town known for it.", "ذوق الأكلة الوطنية بمدينة معروفة فيها.", [Food], "DE", 8),
        new("karak-old-town", "karak", "Karak old town", "بلدة الكرك القديمة", "Walk the streets around the castle and stop for coffee.", "تمشّى بالشوارع حوالين القلعة ووقّف على قهوة.", [Culture, Food], "AE", 6),
        new("karak-bin-hammad", "karak", "Wadi Bin Hammad", "وادي بن حمّاد", "Walk a green gorge with palms and warm water, when conditions are safe.", "امشِ بوادي أخضر فيه نخل ومي دافية، لما تكون الظروف آمنة.", [Nature], "MA", 6, true, true),

        new("dana-village", "dana", "Dana village", "قرية ضانا", "Walk between old stone houses at the edge of the valley.", "امشِ بين بيوت الحجر القديمة على طرف الوادي.", [Culture, Nature], "MA", 8),
        new("dana-trail", "dana", "Dana Biosphere Reserve trail", "مسار محمية ضانا", "Follow a reserve trail with a guide and look out for birds and plants.", "امشِ بمسار بالمحمية مع دليل وشوف الطيور والنباتات.", [Nature], "MD", 9, true),
        new("dana-sunset", "dana", "Sunset over Wadi Dana", "غروب وادي ضانا", "Watch the light change over the valley from the village edge.", "شوف ألوان الغروب فوق الوادي من طرف القرية.", [Nature], "E", 7),
        new("dana-feynan", "dana", "Feynan", "فينان", "Discover ancient copper-mining remains and the desert side of the reserve.", "اكتشف بقايا تعدين النحاس القديمة والجهة الصحراوية من المحمية.", [Culture, Nature], "MA", 6),
        new("dana-crafts", "dana", "Dana craft workshops", "ورش الحرف بضانا", "See jewellery and dried fruit made by people from the area.", "شوف الحلي والفواكه المجففة من شغل أهل المنطقة.", [Culture, Food], "DA", 6),

        new("petra-siq", "petra", "The Siq and the Treasury", "السيق والخزنة", "Start early and walk about 1.2 km through the gorge to Petra's most famous facade.", "ابدأ بدري وامشِ حوالي ١.٢ كم بالسيق لأشهر واجهة بالبتراء.", [Culture, Nature], "M", 10),
        new("petra-royal-tombs", "petra", "Royal Tombs and the Colonnaded Street", "المدافن الملكية وشارع الأعمدة", "Continue past the theatre to the great carved tombs and the city centre.", "كمّل من عند المسرح للمدافن المنحوتة الكبيرة ووسط المدينة.", [Culture], "DA", 9, After: "petra-siq"),
        new("petra-monastery", "petra", "The Monastery (Ad-Deir)", "الدير", "Climb more than 800 steps to one of Petra's largest monuments. Take water and rests.", "اطلع أكثر من ٨٠٠ درجة لواحد من أكبر معالم البتراء. خذ مي وارتاح بالطريق.", [Culture, Nature], "MA", 8, true, After: "petra-siq"),
        new("petra-museum", "petra", "Petra Museum", "متحف البتراء", "Learn how the Nabataeans built the city and managed its water.", "اعرف كيف بنى الأنباط مدينتهم وكيف أداروا المي.", [Culture], "AD", 7),
        new("petra-little", "petra", "Little Petra", "البتراء الصغيرة", "Explore a smaller, quieter gorge with rooms carved in the rock.", "استكشف سيق أصغر وأهدى فيه غرف منحوتة بالصخر.", [Culture, Nature], "AM", 8),
        new("petra-high-place", "petra", "High Place of Sacrifice trail", "مسار المذبح", "Take the stepped trail for a high view over the ancient city.", "اطلع المسار المدرّج وشوف المدينة القديمة من فوق.", [Nature, Culture], "MA", 6, true, After: "petra-siq"),
        new("petra-cooking", "petra", "Dinner in Wadi Musa", "عشا بوادي موسى", "Try Jordanian dishes close to the visitor centre, or book a cooking evening.", "جرّب أكل أردني قريب من مركز الزوار، أو احجز أمسية طبخ.", [Food], "E", 7),
        new("petra-shobak", "petra", "Shobak Castle", "قلعة الشوبك", "Visit the hilltop Crusader castle north of Petra.", "زور القلعة الصليبية على التلة شمال البتراء.", [Culture], "MA", 6),

        new("rum-jeep", "wadi-rum", "Desert drive with a local driver", "جولة بالصحراء مع سائق محلي", "See the red dunes, rock bridges and Khazali Canyon inscriptions.", "شوف الرمال الحمرا والجسور الصخرية ونقوش وادي الخزعلي.", [Nature, Culture], "MA", 10),
        new("rum-sunset", "wadi-rum", "Desert sunset", "غروب الصحراء", "Climb a low rock or dune and watch the colours change.", "اطلع على صخرة واطية أو تلة رمل وشوف الألوان بتتغير.", [Nature], "AE", 8),
        new("rum-zarb", "wadi-rum", "Zarb dinner at a desert camp", "عشا زرب بمخيم صحراوي", "Try meat and vegetables cooked under the sand, then look at the stars.", "ذوق اللحم والخضرة المطبوخين تحت الرمل، وبعدها شوف النجوم.", [Food, Nature], "E", 9),
        new("rum-camel", "wadi-rum", "Short camel ride", "ركوب جمال لوقت قصير", "Cross a quiet part of the valley at walking pace.", "اقطع جزء هادي من الوادي على مهلك.", [Nature], "MA", 6),
        new("rum-hike", "wadi-rum", "Guided rock and canyon walk", "مشي بين الصخور مع دليل", "Go on foot with a local guide on a route that suits your group.", "امشِ مع دليل محلي بمسار يناسب مجموعتك.", [Nature], "MD", 7, true),
        new("rum-village", "wadi-rum", "Tea in Rum village", "شاي بقرية رم", "Meet the community and hear about Bedouin life.", "تعرّف على أهل المنطقة واسمع عن حياة البدو.", [Culture, Food], "DA", 6),

        new("aqaba-snorkel", "aqaba", "Snorkel or dive in the Red Sea", "سنوركل أو غوص بالبحر الأحمر", "See coral and fish with a licensed operator.", "شوف المرجان والسمك مع مشغّل مرخّص.", [Nature], "MD", 9, false, true),
        new("aqaba-boat", "aqaba", "Glass-bottom boat", "قارب بقاع زجاجي", "See the reef without getting wet.", "شوف المرجان بدون ما تنزل عالمي.", [Nature], "DA", 7),
        new("aqaba-castle", "aqaba", "Aqaba Castle and the old town", "قلعة العقبة والبلدة القديمة", "Visit the Mamluk-era fort and the streets around it.", "زور القلعة المملوكية والشوارع حواليها.", [Culture], "AM", 7),
        new("aqaba-sayadieh", "aqaba", "Sayadieh by the sea", "صيادية على البحر", "Try the local dish of spiced fish and rice.", "ذوق أكلة السمك والرز المبهّر المعروفة بالعقبة.", [Food], "ED", 8),
        new("aqaba-beach", "aqaba", "South Beach", "الشاطئ الجنوبي", "Take a slow afternoon by the water.", "خذ عصرية هادية جنب البحر.", [Nature], "AD", 6),
        new("aqaba-souk", "aqaba", "Aqaba evening market", "سوق العقبة المسائي", "Browse spices, sweets and small gifts.", "لفّ بين البهارات والحلويات والهدايا الصغيرة.", [Food, Culture], "E", 5),

        new("azraq-wetland", "azraq", "Azraq Wetland Reserve", "محمية الأزرق المائية", "Follow the boardwalk and look for resident and migrating birds.", "امشِ على الممر الخشبي وشوف الطيور المقيمة والمهاجرة.", [Nature], "MA", 9),
        new("azraq-castle", "azraq", "Azraq Castle", "قلعة الأزرق", "Explore the black basalt fort linked to T. E. Lawrence.", "استكشف قلعة البازلت الأسود المرتبطة بلورنس.", [Culture], "DA", 8),
        new("azraq-amra", "azraq", "Quseir Amra", "قصير عمرة", "See the painted walls of this Umayyad UNESCO site.", "شوف الرسومات على جدران هذا الموقع الأموي المسجّل باليونسكو.", [Culture], "MA", 9),
        new("azraq-shaumari", "azraq", "Shaumari Wildlife Reserve", "محمية الشومري", "Look for Arabian oryx on a visit arranged with the reserve.", "شوف المها العربي بزيارة مرتّبة مع المحمية.", [Nature], "MA", 7),
        new("azraq-dinner", "azraq", "Dinner in Azraq", "عشا بالأزرق", "Taste the mix of Druze, Chechen and Bedouin cooking in town.", "ذوق خليط الأكل الدرزي والشيشاني والبدوي بالبلدة.", [Food], "ED", 6)
    ];

    private static readonly Dictionary<string, Stop> StopsById = All.ToDictionary(stop => stop.Id);
    private static readonly Dictionary<string, Area> AreasById = Areas.ToDictionary(area => area.Id);
    public static Stop? Find(string id) => StopsById.GetValueOrDefault(id);
    public static Area? FindArea(string? id) => id is null ? null : AreasById.GetValueOrDefault(id);

    private static readonly Dictionary<string, string> PlaceAreas = new(StringComparer.OrdinalIgnoreCase)
    {
        ["Umm Qais"] = "umm-qais", ["Al-Himma"] = "umm-qais", ["Wadi al-Yarmouk"] = "umm-qais", ["Yarmouk Forest Reserve"] = "umm-qais",
        ["Pella (Tabaqat Fahl)"] = "pella", ["Jordan Valley"] = "pella", ["Deir Alla"] = "pella",
        ["Dead Sea"] = "dead-sea", ["Sweimeh"] = "dead-sea", ["South Shuna"] = "dead-sea", ["Baptism Site (Al-Maghtas)"] = "dead-sea",
        ["Wadi Mujib"] = "dead-sea", ["Mujib Biosphere Reserve"] = "dead-sea",
        ["Wadi Rum"] = "wadi-rum", ["Disi"] = "wadi-rum", ["Humayma"] = "wadi-rum", ["Quweira"] = "wadi-rum",
        ["Azraq"] = "azraq", ["Azraq Castle"] = "azraq", ["Azraq Wetland Reserve"] = "azraq",
        ["Ma'an"] = "", ["Al-Jafr"] = "", ["Ras An-Naqab"] = ""
    };

    private static readonly Dictionary<string, string> GovernorateAreas = new(StringComparer.OrdinalIgnoreCase)
    {
        ["Amman"] = "amman", ["Balqa"] = "salt", ["Jerash"] = "jerash", ["Ajloun"] = "ajloun", ["Irbid"] = "irbid", ["Madaba"] = "madaba",
        ["Karak"] = "karak", ["Tafilah"] = "dana", ["Ma'an"] = "petra", ["Aqaba"] = "aqaba"
    };

    // Mafraq and Zarqa have no stops here yet, so their places belong to no area.
    public static Area? AreaOf(string placeEnglishName, string? governorate) =>
        FindArea(PlaceAreas.TryGetValue(placeEnglishName, out var area) ? area :
            governorate is null ? null : GovernorateAreas.GetValueOrDefault(governorate));
}
