(function () {
  "use strict";

  const guides = {
    pella: {
      story: [["A city hidden in the hills","مدينة بين التلال"],["Pella lies above the Jordan Valley. The remains of theatres, baths and houses offer traces of everyday life across different periods.","طبقة فحل بتطلّ على وادي الأردن. بقايا المسرح والحمّامات والبيوت بتحكي عن تفاصيل الحياة اليومية بعصور مختلفة."]],
      route: [[["Valley viewpoint","مطلّ الغور"],["Take in the hills before following the paths through the site.","تأمّل التلال قبل ما تتبع الممرات بين الآثار."]],[["The old city","المدينة القديمة"],["Look for the spaces where people would have gathered.","دور عالساحات اللي كان الناس يجتمعوا فيها."]]],
      tips:[["Leave time to pause and look across the valley.","اترك وقت توقف وتتطلّع عالغور."]],
    },
    azraq: {
      story: [["An oasis on the birds’ route","واحة ع طريق الطيور"],["The wetland’s pools and reeds form a resting place for migrating birds. Give your eyes time to adjust and the landscape begins to move.","برك المحمية والقصب فيها محطة راحة للطيور المهاجرة. أعطِ عينك وقت تتعوّد عالهدوء وبتبلّش تلاحظ الحركة."]],
      route: [[["The water’s edge","طرف المي"],["Pause by the reeds and listen before moving on.","وقف عند القصب واسمع شوي قبل ما تكمّل."]],[["Birdwatching","مراقبة الطيور"],["Look across the pools from a distance.","تطلّع عالبرك من بعيد."]]],
      tips:[["Bring binoculars if you have them.","إذا عندك منظار، خذه معك."]],
    },
    irbid: {
      story: [
        ["The north, one street at a time","الشمال، حارة ورا حارة"],
        ["Start at Dar Al-Saraya, then let the market set the pace. Look up at the stone arches, listen to the conversations around the shops, and stop for coffee when you find a corner you like.", "ابدأ من دار السرايا، وبعدين خلّي السوق يحدّد خطوتك. ارفع عينك للأقواس الحجرية، اسمع حكي الناس عند الدكاكين، واقعد لقهوة أول ما تعجبك زاوية."],
      ],
      route: [
        [["Dar Al-Saraya","دار السرايا"],["Take a moment to look closely at the stonework.","خذ لحظة وتأمّل تفاصيل الحجر."]],
        [["Downtown market","سوق وسط البلد"],["Walk through the shopfronts and pause for a coffee.","تمشّى بين الدكاكين ووقف ع كاسة قهوة."]],
      ],
      tips: [["Leave time to explore at a walking pace.","اترك وقت للمشي على مهلك."]],
    },
    amman: {
      story: [
        ["A city you read in layers", "مدينة بتنقرا طبقة طبقة"],
        ["From Jabal al-Qal’a, look from the remains of the Temple of Hercules toward the houses across the valley. The ancient site and the city’s ordinary balconies share the same view. Down in Al-Balad, that relationship feels closer: stairs link hill and market, while the Roman Theatre opens onto a neighbourhood that still buys, sells and meets around it.", "من جبل القلعة، مدّ نظرك من بقايا معبد هرقل للبيوت ع الجبل المقابل. الآثار وشرفات الناس العادية بتجتمع بنفس المشهد. ولما تنزل ع وسط البلد، بتقرب الحكاية أكثر: الأدراج بتربط الجبل بالسوق، والمدرّج الروماني بطلّ على حيّ لسه الناس فيه بتبيع وبتشتري وبتلتقي."],
      ],
      route: [
        [["Jabal al-Qal’a", "جبل القلعة"], ["Take a slow circuit of the hill and look for the same streets from different viewpoints.", "لفّ الجبل على مهلك، وحاول تميّز نفس الشوارع من أكثر من مطلّ."]],
        [["Roman Theatre", "المدرّج الروماني"], ["Look back from the seating toward the square to see how the theatre sits within downtown.", "لفّ نظرك من الدرجات للساحة، وانتبه كيف المدرّج جزء من قلب البلد."]],
        [["Al-Balad at table", "قعدة بوسط البلد"], ["Leave time for falafel, coffee or a market walk. Give yourself room to follow a side street that catches your eye.", "اترك وقت للفلافل أو القهوة أو لفّة بالسوق، وخذ راحتك تدخل زقاق شدّ عينك."]],
      ],
      tips: [
        ["Start at the Citadel, then leave enough time for the Roman Theatre and a slow walk through Al-Balad.", "ابدأ من جبل القلعة، واترك وقتاً للمدرج الروماني ومشوار على مهل بوسط البلد."],
        ["Make a breakfast stop for hummus and falafel. The downtown stairs can be steep, so pick a route that suits your group.", "خلّي فطورك حمص وفلافل من وسط البلد. بعض الأدراج شديدة الانحدار، فاختار مسار يناسب مجموعتك."],
      ],
    },
    salt: {
      story: [
        ["Hospitality built into the streets", "الضيافة محفورة بشوارعها"],
        ["As-Salt’s old houses climb the slopes close together. Their yellow limestone gives the town its colour, and the balconies, stairways and doorways show how neighbours moved between the hills, shops and gathering places. Pause at street level as well as at the viewpoints. The details around a single doorway can tell you more than a panoramic photo.", "بيوت السلط القديمة طالعة ع التلال وقريبة من بعض. حجرها الأصفر هو لون المدينة، والشرفات والأدراج والأبواب بتحكي كيف الجيران كانوا يتنقلوا بين البيوت والسوق ومجالسهم. وقف شوي عند مستوى الشارع، زي ما بتوقف على المطلّ. تفصيلة حوالين باب واحد مرات بتحكيلك أكثر من صورة للمدينة كلها."],
      ],
      route: [
        [["Al-Hammam Street", "شارع الحمّام"], ["Begin in the market and look above the shop signs for the old windows and stonework.", "ابدأ من السوق وارفع عينك فوق يافطات المحلات حتى تشوف الشبابيك القديمة ونقش الحجر."]],
        [["Beit Jaber and its surroundings", "بيت جابر ومحيطه"], ["Take in the façade and notice how the surrounding stairs connect several levels of the town.", "تأمّل واجهة البيت ولاحظ كيف الأدراج اللي حواليه بتربط مستويات مختلفة من المدينة."]],
        [["A pause in the old town", "وقفة بالبلدة القديمة"], ["Take coffee or a rest before climbing to a viewpoint over the yellow-stone neighbourhoods.", "اقعد لقهوة أو استراحة قبل ما تطلع على مطلّ وتشوف الأحياء الحجرية الصفراء من فوق."]],
      ],
      tips: [
        ["Walk Al-Hammam Street and look up at the yellow-stone façades, balconies and arched windows.", "تمشّى بشارع الحمّام وارفع نظرك للواجهات الحجرية الصفراء والشرفات والشبابيك المقوّسة."],
        ["Leave time for a conversation in the old market. Wear shoes that feel steady on the town’s steep steps.", "اترك وقت لسوالف السوق القديم، والبس حذاء مريح لأدراج المدينة الطالعة والنازلة."],
      ],
    },
    jerash: {
      story: [
        ["How an ancient city gathered", "كيف كانت المدينة تجتمع"],
        ["The Oval Plaza, the Cardo and the theatres help you read Jerash as a place where people met, traded and watched performances. Follow the line of the paving and notice how the columns mark a route through the city. In the theatre, take a moment to see what the audience would have seen from the rows of stone seats.", "الساحة البيضاوية وشارع الأعمدة والمسارح بخلّوك تقرأ جرش كمكان كان الناس فيه يلتقوا ويتاجروا ويحضروا العروض. اتبع خط البلاط وشوف كيف الأعمدة بترسم طريق داخل المدينة. وبالمسرح، وقف شوي وتخيّل المشهد من مكان الجمهور على المقاعد الحجرية."],
      ],
      route: [
        [["Oval Plaza", "الساحة البيضاوية"], ["Step out toward the middle to see how the curve of columns frames the open space.", "اطلع باتجاه نصّ الساحة عشان تشوف كيف قوس الأعمدة بحضن المساحة المفتوحة."]],
        [["The Cardo", "شارع الأعمدة"], ["Follow the long axis and look for the worn surfaces underfoot as well as the stone capitals above.", "امشِ بطول الشارع وانتبه للبلاط المهترئ تحت رجليك زي ما بتنتبه لتيجان الأعمدة فوقك."]],
        [["South Theatre", "المسرح الجنوبي"], ["Pause long enough to compare the view from the orchestra floor and from higher seating if it is accessible to you.", "إذا الدرج بناسبك، قارن بين المشهد من أرضية المسرح والمشهد من المقاعد الأعلى."]],
      ],
      tips: [
        ["Read the ruins as a city. Follow the route from the Oval Plaza along the colonnaded street and pause at a theatre.", "اقرأ الآثار كأنها مدينة حيّة. امشِ من الساحة البيضاوية على شارع الأعمدة، ووقف عند أحد المسارح."],
        ["Plan breaks between the open plazas. Bring water and shoes for uneven paving.", "خطّط لاستراحات بين الساحات المكشوفة، وخذ مي وحذاء مناسب للبلاط غير المستوي."],
      ],
    },
    ajloun: {
      story: [
        ["From castle stone to forest shade", "من حجر القلعة لظلّ الشجر"],
        ["The castle makes more sense when you look out from it. Its hilltop position opens up views across the ridges and valleys that shape this part of northern Jordan. Later, a walk among the trees gives you a different way to read those hills, from the shade on the path to the small changes in terrain underfoot.", "قلعة عجلون بتفهمها أكثر لما تطلّ من عندها. موقعها ع القمّة بكشف التلال والأودية اللي بتشكّل هالجزء من شمال الأردن. بعدين، مشوار بين الشجر بعرّفك على نفس التلال من قريب، من ظلّ الدرب للتغيّرات الصغيرة بالأرض تحت رجليك."],
      ],
      route: [
        [["Ajloun Castle", "قلعة عجلون"], ["Explore the passageways, then stop where you can see how the castle commands the ridge.", "تمشّى بممرات القلعة، وبعدين وقف بمكان يبيّن كيف موقعها بشرف على التلة."]],
        [["A wooded walk", "مشي بين الأشجار"], ["Choose a route in the Ajloun hills that suits the group’s pace and the day’s conditions.", "اختار مسار بتلال عجلون يناسب مشي المجموعة ووضع الجو بهاليوم."]],
        [["A hillside pause", "وقفة ع التلّ"], ["Leave a little time for tea and one last look at the hills on the way out.", "خلّي وقت لشاي وآخر نظرة للتلال قبل الرجعة."]],
      ],
      tips: [
        ["Give the castle its own stop, then spend part of the day on a wooded walk in the Ajloun hills.", "خصّص وقت لقلعة عجلون، وبعدها خذ لك مشوار بين أشجار التلال."],
        ["A picnic or a stop for tea suits the pace here. Check trail access if your visit follows rain.", "قعدة شاي أو نزهة خفيفة بتناسب هدوء المكان. إذا كانت الزيارة بعد المطر، تأكد من وضع المسارات."],
      ],
    },
    "umm-qais": {
      story: [
        ["The dark stone of Gadara", "حجر جدارا الأسود"],
        ["The basalt of ancient Gadara gives Umm Qais a different palette from the pale stone of Jerash. Look closely at the dark theatre seats and the light around their edges. At the edge of the ruins, the sense of scale changes as the land opens out beyond the last stone walls.", "حجر جدارا البازلتي بعطي أم قيس لون مختلف عن حجر جرش الفاتح. قرّب من مقاعد المسرح الداكنة ولاحظ كيف الضوء برسم أطرافها. ولما توصل لطرف الآثار، فجأة بتتغيّر المسافة وبتنفتح الأرض من ورا آخر جدار."],
      ],
      route: [
        [["Basalt theatre", "المسرح البازلتي"], ["Start with the steps and seating to get a feel for the stone that gives the site its character.", "ابدأ بالأدراج والمقاعد حتى تتعرّف على الحجر اللي بعطي الموقع روحه."]],
        [["Ancient lanes", "الممرّات الأثرية"], ["Take a slower walk among the low walls and paved paths instead of going straight to the overlook.", "تمشّى على مهلك بين الجدران الواطية والممرّات المبلّطة قبل المطلّ."]],
        [["The overlook", "المطلّ"], ["On a clear day, give your eyes a minute to adjust from the detail of the ruins to the far horizon.", "بيوم صافٍ، أعطِ عينك دقيقة تنتقل من تفاصيل الآثار للأفق البعيد."]],
      ],
      tips: [
        ["Give the basalt theatre and stone lanes time of their own before heading for the broad views.", "خذ وقتك بين المسرح البازلتي والممرات الحجرية قبل ما تطلع على الإطلالات الواسعة."],
        ["Choose a clear day if the view matters to you, and pause for lunch in the village before the drive back.", "اختار يوم صافي إذا الإطلالة بتهمّك، وخلّي للغدا بالبلدة وقت قبل الرجعة."],
      ],
    },
    madaba: {
      story: [
        ["A map you read at your feet", "خريطة بتقراها عند رجليك"],
        ["The mosaic in St George’s Church rewards a patient look. Its fragments still hold streets, buildings and place names made from small pieces of coloured stone. On Mount Nebo the perspective reverses. The marks on a floor give way to a landscape you can look across for yourself.", "الفسيفساء بكنيسة القديس جورج بدها نظرة على مهل. بالقطع اللي ظلّت منها لسه بتقدر تميّز شوارع ومباني وأسماء أماكن من حجارة صغيرة ملوّنة. وعلى جبل نيبو بتنقلب النظرة: من علامات على أرضية لمشهد مفتوح بتقدر تتأمّله بنفسك."],
      ],
      route: [
        [["St George’s Church", "كنيسة القديس جورج"], ["Pick one detail on the map and follow how the stone pieces form its edges and colours.", "اختار تفصيلة من الخريطة وتتبّع كيف الحجارة الصغيرة بتشكّل حدودها وألوانها."]],
        [["Mosaic craft in town", "حرفة الفسيفساء بالمدينة"], ["If you visit a workshop, ask how an artisan chooses and fits the pieces before the pattern is fixed.", "إذا زرت ورشة، اسأل الحرفي كيف بختار القطع وبركّبها قبل ما يثبّت الرسمة."]],
        [["Mount Nebo", "جبل نيبو"], ["Leave time for the valley viewpoint as well as the mosaics at the site.", "اترك وقت لإطلالة الوادي زي ما بتترك وقت للفسيفساء بالموقع."]],
      ],
      tips: [
        ["Pick out details on the mosaic map at St George’s Church, then look for the same craft on a walk through town.", "تأمّل تفاصيل خريطة الفسيفساء بكنيسة القديس جورج، وبعدها دور على أثر هالحرفة وأنت بتتمشّى بالمدينة."],
        ["Save Mount Nebo for a separate stop. Check visiting hours for both places before your outing.", "خلّي جبل نيبو محطة لحالها، وتأكد من أوقات الزيارة بالموقعين قبل الطلعة."],
      ],
    },
    "dead-sea": {
      story: [
        ["What the water leaves behind", "شو بتترك المي وراها"],
        ["The Dead Sea is a place where the shoreline deserves as much attention as the view. Look for pale salt deposits against the darker water and the changing outlines of the hills as the light shifts. On the northern Jordanian shore, a quiet hour here offers a different rhythm from the city and castle chapters.", "بالبحر الميت، حافة المي بتستاهل نفس الانتباه اللي بتعطيه للإطلالة. دور على ترسّبات الملح الفاتحة جنب المي الغامقة، وشوف كيف ملامح التلال بتتغيّر مع الضوء. ع الشاطئ الأردني الشمالي، ساعة هادية هون إلها إيقاع مختلف عن المدن والقلاع اللي مرقنا فيها."],
      ],
      route: [
        [["Northern shore", "الشاطئ الشمالي"], ["Start with a look across the basin, then turn your attention back to the textures near the water.", "ابدأ بنظرة عبر الحوض كله، وبعدين ارجع قرّب ع التفاصيل اللي عند المي."]],
        [["A designated beach", "شاطئ مخصّص للسباحة"], ["If floating is part of the day, choose a managed beach and follow the posted guidance.", "إذا الطفو جزء من الطلعة، اختار شاطئ مخدوم والتزم بالتعليمات الموجودة بالمكان."]],
        [["The last light", "آخر ضوّ النهار"], ["Give yourself an unhurried stop by the shore before heading back up into the hills.", "اعطِ حالك قعدة على مهل عند الشط قبل طلعة الرجعة ع التلال."]],
      ],
      tips: [
        ["Make the shoreline the main stop. Leave time for the changing light across the water and hills.", "خلّي الشط محطتك الرئيسية، واترك وقت تراقب كيف بتتغيّر الإضاءة على المي والتلال."],
        ["If you plan to float, check beach access and choose a managed spot with showers.", "إذا ناوي تطفو بالمي، تأكد من طريقة الدخول واختار شاطئ مخدوم بدشّات."],
      ],
    },
    karak: {
      story: [
        ["Two ways to know Karak", "طريقتين تتعرّف فيهم ع الكرك"],
        ["The castle tells the story of a town positioned high above its surroundings. Inside, the heavy stone and long corridors set the pace. Outside, the streets lead back to everyday Karak. There’s a second story at the table, where jameed brings its distinctive tang to mansaf and a shared meal gives you time to listen.", "القلعة بتحكي قصة مدينة واقفة فوق محيطها. جوّاها، الحجر الثقيل والممرّات الطويلة بخلّوك تبطّئ. وبرّا، الشوارع بترجّعك للكرك اليومية. وعلى السفرة حكاية ثانية: الجميد بعطي المنسف طعمه المميّز، والأكل سوا بيعطيك وقت تسمع حكايات الناس."],
      ],
      route: [
        [["Karak Castle", "قلعة الكرك"], ["Walk the corridors and look out from the accessible viewpoints to read the shape of the ridge.", "امشِ بالممرّات وطلّ من الأماكن المتاحة حتى تشوف شكل التلة من فوق."]],
        [["The town around the walls", "المدينة حول الأسوار"], ["Continue on foot into the streets around the castle, where the visit shifts back to the life of the town.", "كمّل مشي بالشوارع حوالين القلعة، هون الزيارة بترجع لحياة المدينة اليومية."]],
        [["Mansaf and jameed", "المنسف والجميد"], ["Plan a proper lunch break and ask what gives this version of mansaf its flavour.", "خلّي للغدا وقته واسأل شو اللي بعطي منسف المكان هالنكهة."]],
      ],
      tips: [
        ["Walk the castle corridors first, then return to the town streets for a different view of Karak.", "ابدأ بممرات القلعة، وبعدها ارجع لشوارع الكرك حتى تشوف وجه ثاني للمدينة."],
        ["Make lunch part of the visit. Try mansaf and ask how the jameed gives the dish its character.", "خلّي الغدا جزء من الزيارة. جرّب المنسف واسأل عن نكهة الجميد وكيف بتعطي الطبخة طابعها."],
      ],
    },
    dana: {
      story: [
        ["A village at the edge of the valley", "قرية على طرف الوادي"],
        ["Dana’s stone houses and terraces make the edge of the valley feel inhabited. From the village, look for the small shapes of walls and paths before letting your eye follow the slopes into the reserve. The village and the longer trails offer different ways into the same landscape.", "بيوت ضانا الحجرية ومصاطبها بتخلّي طرف الوادي يحسّسك إنه مكان عايش. من القرية، انتبه أول للجدران والدروب الصغيرة، وبعدها خلّي عينك تكمل مع المنحدرات لجوا المحمية. مشوار القرية والدروب الأطول طريقتين تشوف فيهم نفس المكان."],
      ],
      route: [
        [["Stone lanes", "أزقّة القرية الحجرية"], ["Begin among the houses and allow time to look back at the terraces from the village edge.", "ابدأ من بين البيوت وخذ وقت ترجع بنظرك للمصاطب من طرف القرية."]],
        [["Valley viewpoint", "مطلّ الوادي"], ["Watch how the ridges overlap in the distance before deciding how far you want to walk.", "راقب كيف التلال بتتداخل من بعيد قبل ما تقرر قديش بدك تكمل مشي."]],
        [["A trail at your pace", "درب على قدّ مشيك"], ["Choose between a short outing and a longer reserve route, depending on conditions and the group’s experience.", "اختار بين مشوار قصير ودرب أطول بالمحمية حسب وضع المسار وخبرة المجموعة."]],
      ],
      tips: [
        ["Start in the stone village and stop above the valley before deciding how far you want to walk.", "ابدأ من القرية الحجرية ووقف عند مطل الوادي قبل ما تقرر قديش بدك تمشي."],
        ["For a longer hike, ask the reserve about trail conditions and whether your route needs a guide.", "إذا بدك مشي أطول، اسأل المحمية عن حالة الدرب وإذا المسار بحاجة لدليل."],
      ],
    },
    petra: {
      story: [
        ["A city shaped with water and stone", "مدينة شكلتها المي والحجر"],
        ["The Treasury is the moment many visitors remember, and the walk to it explains part of Petra’s ingenuity. Look for the channels cut along the Siq and notice how the passage shifts from shadow to light. Inside the city, carved façades and other remains show different ways the Nabataeans worked with the sandstone around them.", "الخزنة هي اللحظة اللي بتضل بذاكرة كثير من الزوّار، والمشي إلها بيفسّر جزء من ذكاء أهل البتراء. انتبه للقنوات المحفورة على طول السيق، وشوف كيف الممرّ بنتقل من الظل للضوّ. جوّا المدينة، الواجهات المنحوتة وبقاياها بتبيّن كيف الأنباط اشتغلوا مع الحجر الرملي اللي حواليهم."],
      ],
      route: [
        [["The Siq", "السيق"], ["Walk slowly enough to notice the colour bands and water channels before the passage opens.", "امشِ على مهل عشان تلاحظ طبقات اللون وقنوات المي قبل ما ينفتح الممرّ."]],
        [["The Treasury", "الخزنة"], ["Take a pause across from the façade and let your eyes travel from the doorway up to the carved details.", "وقف قبالة الواجهة، وخلي عينك تطلع من الباب للتفاصيل المنحوتة فوق."]],
        [["Further into Petra", "أبعد جوّا البتراء"], ["If your group has time and energy, continue toward the Royal Tombs and allow for the return walk.", "إذا مع المجموعة وقت وطاقة، كمّلوا باتجاه المقابر الملكية واحسبوا حساب مشوار الرجعة."]],
      ],
      tips: [
        ["Leave time for the Siq itself. Look for traces of the water channels before the Treasury comes into view.", "اترك وقت للسيق نفسه، وانتبه لآثار قنوات المي قبل ما تطلّ عليك الخزنة."],
        ["Choose your second stop inside the city based on your group’s pace. Keep water and time for the return walk.", "اختار محطتك الثانية جوّا المدينة حسب وتيرة مجموعتك، وخلي معك مي ووقت لمشوار الرجعة."],
      ],
    },
    "wadi-rum": {
      story: [
        ["The desert changes with the light", "الصحراء بتتغيّر مع الضوّ"],
        ["Between the sandstone walls, the scale of Wadi Rum becomes clearer with each stop. A formation that looks close may be across a whole valley. Go with a local host to hear the names and stories attached to the landscape, then give sunset enough time to see the colour fade from the cliffs.", "بين جدران الحجر الرملي، حجم وادي رم بيوضح مع كل وقفة. صخرة بتبين قريبة ممكن يكون بينك وبينها وادٍ كامل. روح مع مضيف من المنطقة حتى تسمع أسماء الأماكن وحكاياتها، وبعدين اعطي الغروب وقت تشوف كيف اللون بطلع من الجروف شوي شوي."],
      ],
      route: [
        [["Start with your host", "ابدأ مع مضيفك"], ["Agree on the meeting point and ask which formations the outing will stop at.", "اتفقوا وين اللقاء واسأل عند أي تشكيلات صخرية رح توقفوا بالطلعة."]],
        [["From the valley to the dunes", "من الوادي للكثبان"], ["At each stop, take a little time outside the vehicle to look back across the ground you just crossed.", "بكل وقفة، انزل شوي من السيارة وطلّ ع المسافة اللي قطعتها للتوّ."]],
        [["Sunset and Bedouin tea", "الغروب والشاي البدوي"], ["When the light drops, slow down for tea or stay a little longer if your outing includes time under the stars.", "لما يخفّ الضوّ، تمهّل مع كاسة شاي، أو ضلّ شوي إذا طلعتك فيها وقت تحت النجوم."]],
      ],
      tips: [
        ["Set aside part of the afternoon for sandstone formations, then give sunset a quiet stop of its own.", "خصّص جزء من العصر للتشكيلات الصخرية، وخلي للغروب وقفة هادية لحاله."],
        ["Ask your host where to meet and what the outing includes. Pack a layer if you’re staying after sundown.", "اسأل المضيف وين اللقاء وشو بتشمل الطلعة. خذ طبقة زيادة إذا ناوي تضل بعد المغيب."],
      ],
    },
    aqaba: {
      story: [
        ["The coast has two views", "للبحر وجهين بالعقبة"],
        ["Aqaba reads differently from the waterfront and from the water itself. From the shore, fishing boats and mountains frame the gulf. Below the surface, the reef gives the city a whole other landscape. A good visit leaves time for both the rhythm of the town and a slower look at the Red Sea.", "العقبة بتبين بشكل من الكورنيش، وبشكل ثاني من المي نفسها. من الشط، القوارب والجبال حواليك بترسم حدود الخليج. وتحت سطح المي، الشعاب المرجانية بتفتح مشهد ثاني للمدينة. خلّي بزيارتك وقت لنبض السوق والكورنيش، ووقت تشوف البحر الأحمر على مهل."],
      ],
      route: [
        [["The waterfront", "الكورنيش"], ["Start by the sea and watch the light change across the boats and the hills opposite.", "ابدأ عند البحر وراقب كيف الضوّ بتغيّر ع القوارب والجبال اللي قبالك."]],
        [["The Red Sea up close", "البحر الأحمر من قريب"], ["Choose a beach visit or ask a local operator about a reef outing that suits your experience.", "اختار قعدة ع الشط، أو اسأل مشغّل محلي عن طلعة ع الشعاب تناسب خبرتك."]],
        [["Back to the town", "رجعة ع المدينة"], ["End with a seafood meal or a last walk near the water before leaving the southern coast.", "اختم بغدا سمك أو آخر مشوار جنب المي قبل ما تودّع ساحل الجنوب."]],
      ],
      tips: [
        ["Pair an early waterfront walk with a seafood lunch, and leave the afternoon open for time by the Red Sea.", "اجمع بين مشوار بكّير عالكورنيش وغدا سمك، واترك العصر مفتوح لقعدة عند البحر الأحمر."],
        ["If you want to snorkel, ask a local operator about conditions and choose an outing that suits your group’s experience.", "إذا بدك تجرّب السنوركل، اسأل مشغّل محلي عن حالة البحر واختار طلعة تناسب خبرة مجموعتك."],
      ],
    },
  };


  const slug = new URLSearchParams(location.search).get("place");
  if (!Object.hasOwn(guides, slug)) return;
  const guide = guides[slug];
  const chapter = document.getElementById(slug);
  const main = document.getElementById("main");
  if (!chapter) return;
  const next = chapter.nextElementSibling;
  const nextName = next?.querySelector("h2");
  const placeName = chapter.querySelector("h2");
  const heading = document.createElement("h1");
  heading.append(...placeName.childNodes);
  heading.dataset.pageTitle = placeName.dataset.placeName + " · Roamly";
  placeName.replaceWith(heading);
  chapter.classList.add("jordan-place");
  const articleCopy = chapter.querySelector(".jordan-chapter-copy");
  articleCopy.prepend(chapter.querySelector(".jordan-arrival"));
  const subtitle = articleCopy.querySelector("h3");
  const introduction = document.createElement("h2");
  introduction.className = "jordan-place-intro";
  introduction.append(...subtitle.childNodes);
  subtitle.replaceWith(introduction);
  chapter.querySelector(".jordan-learn").remove();
  chapter.querySelector(".jordan-transition").remove();
  const photo = chapter.querySelector("img");
  if (photo) photo.loading = "eager";

  const wrapper = document.createElement("div");
  wrapper.className = "container jordan-place-wrap";
  const links = document.createElement("nav");
  const back = document.createElement("a");
  back.className = "jordan-learn";
  back.href = "jordan-narrative.html#" + slug;
  links.className = "jordan-place-links";
  links.append(back);
  const nextLink = document.createElement("a");
  if (next) {
    nextLink.className = "jordan-learn";
    nextLink.href = "jordan-narrative.html?place=" + next.id;
    links.append(nextLink);
  }
  const details = document.createElement("div");
  details.className = "jordan-visit-guide";
  details.dataset.userContent = "";
  details.innerHTML = `
    <section class="jordan-guide-story">
      <h2></h2>
      <p></p>
    </section>
    <section class="jordan-guide-route">
      <h2></h2>
      <ol></ol>
    </section>
    <section class="jordan-visit-plan">
      <h2></h2>
      <ul></ul>
    </section>`;
  const [story, itinerary, planning] = details.children;
  const route = itinerary.querySelector("ol");
  const tips = planning.querySelector("ul");
  chapter.querySelector(".jordan-actions").before(details);
  wrapper.append(chapter, links);
  main.replaceChildren(wrapper, main.querySelector(".jordan-credits"));

  const I = window.RoamlyI18n;
  function localize() {
    const arabic = I?.language === "ar";
    const locale = arabic ? 1 : 0;
    back.textContent = arabic ? "ارجع لمسار الحكاية" : "Back to the story";
    if (next) {
      const nextLabel = I?.translate?.(nextName.textContent) || nextName.textContent;
      nextLink.textContent = (arabic ? "كمّل الحكاية · " : "Continue the story · ") + nextLabel;
    }
    story.querySelector("h2").textContent = guide.story[0][locale];
    story.querySelector("p").textContent = guide.story[1][locale];
    itinerary.querySelector("h2").textContent = arabic ? "مسار مقترح للزيارة" : "A route to follow";
    planning.querySelector("h2").textContent = arabic ? "قبل ما تطلع" : "Before you go";
    route.replaceChildren(...guide.route.map(([name, description]) => {
      const item = document.createElement("li");
      const stopName = document.createElement("h3");
      const copy = document.createElement("p");
      stopName.textContent = name[locale];
      copy.textContent = description[locale];
      item.append(stopName, copy);
      return item;
    }));
    tips.replaceChildren(...guide.tips.map((copy) => {
      const tip = document.createElement("li");
      tip.textContent = copy[locale];
      return tip;
    }));
  }
  document.addEventListener("roamly:languagechange", localize);
  localize();
})();
