// The page of one place, opened from "Learn more" on the Jordanian Narrative: photo, short story, three stops and tips.
(function () {
  "use strict";

  const BY_SA_4 = ["CC BY-SA 4.0", "https://creativecommons.org/licenses/by-sa/4.0/"];
  const BY_SA_3 = ["CC BY-SA 3.0", "https://creativecommons.org/licenses/by-sa/3.0/"];
  const CC0 = ["CC0", "https://creativecommons.org/publicdomain/zero/1.0/"];
  // photo: file, English description, Arabic description, photographer, Wikimedia Commons file, licence. Every text is [English, Arabic].
  const guides = {
    amman: {
      photo: ["chapters/amman.jpg", "The Temple of Hercules on the Amman Citadel", "معبد هرقل فوق جبل القلعة بعمّان", "Sura ah83", "Citadal_Hill_of_Amman.jpg", CC0],
      story: [["Every staircase leads to a story", "كل درج بعمّان بيوصّلك لحكاية"],
        ["Stand beside the columns of the Temple of Hercules and the whole city opens in front of you: old stone, white houses and laundry on the balconies. Then take the stairs down. In a few minutes you are in Al-Balad, where the Roman Theatre still sits in the middle of the shops, the coffee and the noise.", "وقف عند عواميد معبد هرقل، وبتنفتح قدامك المدينة كلها: حجر قديم وبيوت بيضا وشرفات عايشة. بعدها انزل مع الدرج. كم دقيقة وبتصير بوسط البلد، والمدرّج الروماني لسه قاعد بين الدكاكين وريحة القهوة وصوت الناس."]],
      route: [[["The Citadel", "جبل القلعة"], ["Walk around the hill and see the city from every side.", "لفّ حوالين الجبل وشوف المدينة من كل جهة."]],
        [["The Roman Theatre", "المدرّج الروماني"], ["Climb a few rows, sit down and watch the square.", "اطلع كم درجة، اقعد، وتفرّج عالساحة."]],
        [["A table in Al-Balad", "قعدة بوسط البلد"], ["Hummus, falafel and tea, then a walk through the market.", "حمص وفلافل وكاسة شاي، وبعدها لفّة بالسوق."]]],
      tips: [["Start at the Citadel in the morning, before the sun gets strong.", "ابدأ بالقلعة الصبح قبل ما تقوى الشمس."], ["The downtown stairs are steep. Wear comfortable shoes.", "أدراج البلد طالعة ونازلة، فالبس حذاء مريح."]],
    },
    salt: {
      photo: ["chapters/salt.jpg", "The hillside houses of As-Salt", "بيوت السلط على التلال", "Tarawneh", "Bait_Jaber_and_Al-Saha_in_Salt,_Jordan_06.JPG", BY_SA_3],
      story: [["The town the colour of honey", "مدينة بلون العسل"],
        ["The houses of As-Salt climb the hills shoulder to shoulder, all built from the same yellow stone. Look up and you find arched windows and carved balconies. Look around and you find neighbours greeting each other across the stairs. Here, hospitality is part of the street.", "بيوت السلط طالعة عالتلال كتف بكتف، وكلها من نفس الحجر الأصفر. ارفع عينك بتلاقي شبابيك مقوّسة وشرفات منقوشة. وتطلّع حواليك بتلاقي الجيران بيسلّموا على بعض من فوق الدرج. الضيافة هون جزء من الشارع."]],
      route: [[["Al-Hammam Street", "شارع الحمّام"], ["Walk through the old market and look above the shop signs.", "تمشّى بالسوق القديم، وارفع عينك فوق يافطات الدكاكين."]],
        [["Abu Jaber House", "بيت أبو جابر"], ["Stop at the façade, then follow the stairs beside it.", "وقف عند الواجهة، وبعدها امشِ مع الدرج اللي جنبها."]],
        [["A view over the town", "مطلّ على المدينة"], ["Climb slowly and see all the yellow roofs together.", "اطلع على مهلك وشوف البيوت الصفرا كلها سوا."]]],
      tips: [["Leave time to talk. People here love to tell you about the town.", "اترك وقت للسوالف. الناس هون بتحب تحكيلك عن المدينة."], ["There are many steps, so choose steady shoes.", "الأدراج كثيرة، فاختار حذاء ثابت."]],
    },
    jerash: {
      photo: ["chapters/jerash-editorial.webp", "The columns of the Oval Plaza in Jerash", "عواميد الساحة البيضاوية بجرش", "Alexey Komarov", "The_oval_Forum,_Ancient_Jerash_-_panoramio.jpg", ["CC BY 3.0", "https://creativecommons.org/licenses/by/3.0/"]],
      story: [["Walk into a Roman city", "ادخل على مدينة رومانية"],
        ["Step into the Oval Plaza and the columns gather around you like open arms. Then follow the long paved street. People once traded here, met their friends and hurried to the theatre. The stone under your feet is still worn from their steps.", "ادخل عالساحة البيضاوية، والعواميد بتلتف حواليك كأنها بتستقبلك. بعدها امشِ بالشارع الطويل المبلّط. هون كان الناس يتاجروا ويلتقوا ويستعجلوا عالمسرح، والحجر تحت رجليك لسه عليه أثر خطواتهم."]],
      route: [[["The Oval Plaza", "الساحة البيضاوية"], ["Stand in the middle and turn around slowly.", "وقف بالنص ولفّ حوالين حالك على مهل."]],
        [["The Cardo", "شارع الأعمدة"], ["Follow the old street and look at the paving and the capitals.", "امشِ بالشارع القديم، وتأمّل البلاط وتيجان العواميد."]],
        [["The South Theatre", "المسرح الجنوبي"], ["Sit where the audience used to sit.", "اقعد مكان ما كان الجمهور يقعد."]]],
      tips: [["Most of the site is in the sun. Bring water and a hat.", "معظم الموقع مكشوف للشمس، فخذ معك مي وطاقية."], ["Give it at least two or three hours.", "اعطيه ساعتين أو ثلاث على الأقل."]],
    },
    ajloun: {
      photo: ["ajloun.jpg", "Ajloun Castle on its green hill", "قلعة عجلون فوق التلة الخضرا", "Hiking in Jordan", "Ajloun_Castle.jpg", BY_SA_4],
      story: [["A castle above the trees", "قلعة فوق الشجر"],
        ["You see the castle long before you reach it, sitting on top of a green hill. From its roof, the valleys of the north run out in every direction. Then go down into the shade of the oak trees. The same hills feel cooler, quieter and much closer.", "القلعة بتبيّن من بعيد قبل ما توصلها، قاعدة فوق تلة خضرا. من سطحها بتمتد أودية الشمال قدامك من كل جهة. بعدها انزل لظلّ شجر البلوط، ونفس التلال بتصير أبرد وأهدى وأقرب."]],
      route: [[["Ajloun Castle", "قلعة عجلون"], ["Walk through the stone passages up to the roof.", "تمشّى بالممرات الحجرية لحد السطح."]],
        [["The forest", "الغابة"], ["Choose a path that suits everyone in the group.", "اختار درب بيناسب الكل."]],
        [["Tea on the hill", "شاي عالتلة"], ["Sit under a tree before the road home.", "اقعد تحت شجرة قبل طريق الرجعة."]]],
      tips: [["Paths can be slippery after rain. Ask before you walk.", "الدروب بتزحلق بعد المطر، فاسأل قبل ما تمشي."], ["Bring a light jacket. It is cooler here than in Amman.", "خذ جاكيت خفيف، الجو هون أبرد من عمّان."]],
    },
    irbid: {
      photo: ["chapters/irbid.jpg", "The entrance of Dar Al-Saraya Museum in Irbid", "مدخل متحف دار السرايا بإربد", "David Stanley", "Dar_As-Saraya_Museum_(36369195750).jpg", ["CC BY 2.0", "https://creativecommons.org/licenses/by/2.0/"]],
      story: [["The north, one street at a time", "عروس الشمال، حارة ورا حارة"],
        ["Begin at Dar Al-Saraya, an old Ottoman building of dark and light stone that is now a museum. Then let the market lead you. Fresh bread, loud greetings, a sweet shop on the corner. Irbid does not show off. It simply invites you in.", "ابدأ من دار السرايا، بناية عثمانية قديمة بحجر أسود وأبيض صارت متحف. بعدها خلّي السوق ياخذك: خبز طازة، سلامات بصوت عالي، ومحل حلو عالزاوية. إربد ما بتتباهى، بس بتقلّك تفضّل."]],
      route: [[["Dar Al-Saraya", "دار السرايا"], ["See the museum rooms and the stone courtyard.", "شوف غرف المتحف والساحة الحجرية."]],
        [["The downtown market", "سوق وسط البلد"], ["Walk between the shops with no plan.", "تمشّى بين الدكاكين بدون خطة."]],
        [["Something sweet", "إشي حلو"], ["End with a plate of knafeh and a coffee.", "اختمها بصحن كنافة وفنجان قهوة."]]],
      tips: [["Go in the morning, when the market is waking up.", "روح الصبح والسوق عم يصحى."], ["Irbid is a good start for Umm Qais or Pella on the same day.", "إربد بداية حلوة لأم قيس أو طبقة فحل بنفس اليوم."]],
    },
    "umm-qais": {
      photo: ["chapters/umm-qais.jpg", "Sunset over the ruins of Gadara in Umm Qais", "الغروب فوق آثار جدارا بأم قيس", "Mohammad hajeer", "2026_Gadara_173.jpg", BY_SA_4],
      story: [["Black stone and a wide horizon", "حجر أسود وأفق مفتوح"],
        ["Ancient Gadara was built from basalt, so its theatre is dark where Jerash is golden. Walk between the low walls until the ground suddenly ends. On a clear day, Lake Tiberias and the hills around it lie below you. Stay for the sunset if you can.", "جدارا القديمة مبنية من البازلت، فمسرحها أسود مثل ما جرش ذهبية. امشِ بين الجدران الواطية لحد ما تخلص الأرض فجأة. بيوم صافي بتشوف بحيرة طبريا والتلال حواليها تحتك. وإذا بتقدر، ضلّك للغروب."]],
      route: [[["The basalt theatre", "المسرح الأسود"], ["Touch the stone and look at the old seats.", "المس الحجر وتأمّل المقاعد القديمة."]],
        [["The old streets", "الشوارع القديمة"], ["Follow the paving between the columns and walls.", "امشِ مع البلاط بين العواميد والجدران."]],
        [["The view", "المطلّ"], ["Give your eyes a minute to reach the horizon.", "أعطِ عيونك دقيقة لتوصل للأفق."]]],
      tips: [["Choose a clear day. The view is half of the visit.", "اختار يوم صافي، المنظر نص الزيارة."], ["Eat lunch in the village before the drive back.", "تغدّى بالقرية قبل طريق الرجعة."]],
    },
    madaba: {
      photo: ["chapters/madaba.jpg", "The mosaic map in St George’s Church, Madaba", "خريطة الفسيفساء بكنيسة القديس جورج بمادبا", "Yong Woo Park", "Madaba_Mosaic_Map_depicting_Jerusalem_and_the_Dead_Sea_Church_of_St_George.jpg", CC0],
      story: [["A map made of tiny stones", "خريطة من حجار صغيرة"],
        ["On the floor of St George’s Church, someone drew the Holy Land with thousands of coloured stones. You can still read the cities, the river and the sea. Then drive up to Mount Nebo and look out. The land from the map is now in front of you.", "على أرضية كنيسة القديس جورج، في حدا رسم الأرض المقدسة بآلاف الحجار الملوّنة. لسه بتقدر تقرا المدن والنهر والبحر. بعدها اطلع على جبل نيبو وتطلّع: الأرض اللي كانت بالخريطة صارت قدامك."]],
      route: [[["St George’s Church", "كنيسة القديس جورج"], ["Find Jerusalem and the Dead Sea on the map.", "دوّر على القدس والبحر الميت بالخريطة."]],
        [["A mosaic workshop", "ورشة فسيفساء"], ["Watch how the small stones become a picture.", "شوف كيف الحجار الصغيرة بتصير لوحة."]],
        [["Mount Nebo", "جبل نيبو"], ["End the day above the valley.", "اختم يومك فوق الوادي."]]],
      tips: [["Check the church hours, especially on Fridays and Sundays.", "تأكد من مواعيد الكنيسة، خصوصًا الجمعة والأحد."], ["Wear modest clothes for both places.", "البس لبس محتشم للمكانين."]],
    },
    "dead-sea": {
      photo: ["dead-sea.jpg", "Straw umbrellas on the Dead Sea beach", "شماسي القش على شاطئ البحر الميت", "لا روسا", "Dead_Sea_beach_00.JPG", BY_SA_4],
      story: [["The sea that carries you", "البحر اللي بيشيلك"],
        ["Lean back and the water does the rest. You float without trying, with the hills on both sides and white salt along the shore. This is the lowest place on earth, and somehow everything feels lighter here.", "ارمي حالك لورا، والمي بتكمّل عنك. بتطفو بدون أي تعب، والتلال من الجهتين والملح الأبيض على طول الشط. إنت بأخفض بقعة بالعالم، ومع هيك كل إشي هون بيصير أخف."]],
      route: [[["The shore", "الشط"], ["Look for the white salt shapes near the water.", "دوّر على أشكال الملح الأبيض عند المي."]],
        [["Float", "الطفو"], ["Go in slowly, lean back and relax.", "ادخل شوي شوي، ارمي ظهرك وارتاح."]],
        [["The sunset", "الغروب"], ["Watch the hills change colour across the water.", "راقب كيف بيتغيّر لون التلال قبالك."]]],
      tips: [["Keep the water away from your eyes, and do not shave that day.", "ابعد المي عن عيونك، ولا تحلق بنفس اليوم."], ["Choose a beach with showers and stay close to the shore.", "اختار شاطئ فيه دشّات، وضلّك قريب من الشط."]],
    },
    karak: {
      photo: ["karak.jpg", "Karak Castle and the town on the ridge", "قلعة الكرك والمدينة على التلة", "Berthold Werner", "Kerak_BW_1.JPG", BY_SA_4],
      story: [["A castle, then a feast", "قلعة، وبعدها سفرة"],
        ["Karak Castle stands on its ridge like the front of a ship. Inside, long dark halls lead you from one century to the next. Outside, the town is waiting with its famous jameed. Sit down for mansaf and the second half of the story begins.", "قلعة الكرك واقفة عالتلة زي مقدمة سفينة. جوّاها ممرات طويلة ومعتمة بتنقلك من زمن لزمن. وبرّا، المدينة بتستنّاك بجميدها المشهور. اقعد عالمنسف، وبيبدأ النص الثاني من الحكاية."]],
      route: [[["Karak Castle", "قلعة الكرك"], ["Walk through the vaulted halls, then up to the walls.", "امشِ بالقاعات المقنطرة، وبعدها اطلع عالأسوار."]],
        [["The town", "المدينة"], ["Take the small streets around the castle.", "ادخل الشوارع الصغيرة حوالين القلعة."]],
        [["Mansaf", "المنسف"], ["Ask about the jameed. Every house has its answer.", "اسأل عن الجميد. كل بيت عنده جواب."]]],
      tips: [["Use your phone light in the lower halls.", "استعمل ضوّ تلفونك بالقاعات التحتانية."], ["Come hungry. Lunch is part of the visit.", "تعال جوعان، الغدا جزء من الزيارة."]],
    },
    dana: {
      photo: ["chapters/dana.jpg", "The stone village of Dana above its valley", "قرية ضانا الحجرية فوق الوادي", "Aktron", "Dana,_rezervace.jpg", BY_SA_4],
      story: [["The village at the edge", "القرية اللي عالحفّة"],
        ["A handful of stone houses, then the ground drops away. Dana sits right above its valley, and the mountains fold behind each other until they turn blue. Mornings here begin with birds, bread and silence.", "كم بيت حجر، وبعدها بتنزل الأرض مرة وحدة. ضانا قاعدة فوق واديها، والجبال ورا بعض لحد ما يصير لونها أزرق. الصبح هون بيبدأ بصوت العصافير وخبز وهدوء."]],
      route: [[["The old village", "القرية القديمة"], ["Walk the stone lanes before the day gets busy.", "تمشّى بالأزقّة الحجرية والدنيا لسه هادية."]],
        [["The valley view", "مطلّ الوادي"], ["Sit at the edge and count the mountains.", "اقعد عالمطلّ وعدّ الجبال."]],
        [["A trail for you", "درب على قدّك"], ["Pick a short walk or a longer one with a guide.", "اختار مشوار قصير أو درب أطول مع دليل."]]],
      tips: [["Ask the reserve about the trails before you start.", "اسأل المحمية عن الدروب قبل ما تبلّش."], ["Nights are cold, even in summer.", "الليل بارد حتى بالصيف."]],
    },
    petra: {
      photo: ["petra.jpg", "Candles in front of the Treasury in Petra at night", "الشموع قدام الخزنة بالبتراء بالليل", "Susanahajer", "Al_khazneh.jpg", BY_SA_4],
      story: [["The rose city shows itself slowly", "الوردية ما بتبيّن مرة وحدة"],
        ["First there is only the Siq, a narrow path between two high walls. You walk, the light changes, and you begin to whisper without knowing why. Then a thin line of pink stone appears, and suddenly the whole Treasury is standing in front of you. The Nabataeans carved it from the mountain itself.", "بالأول ما في غير السيق، ممر ضيّق بين جدارين عاليين. بتمشي والضوّ بيتغيّر، وبتلاقي حالك بتوشوش بدون سبب. بعدها بيبيّن خيط حجر وردي، وفجأة الخزنة كلها واقفة قدامك. الأنباط حفروها من الجبل نفسه."]],
      route: [[["The Siq", "السيق"], ["Walk slowly and find the old water channels.", "امشِ على مهلك ودوّر على قنوات المي القديمة."]],
        [["The Treasury", "الخزنة"], ["Stop for a while before you take the photo.", "وقف شوي قبل ما تتصوّر."]],
        [["The Royal Tombs", "المقابر الملكية"], ["Continue if you have the time and the energy.", "كمّل إذا معك وقت وحيل."]]],
      tips: [["Arrive early. The Siq is cooler and calmer.", "تعال بكّير، السيق أبرد وأهدى."], ["Bring water and save energy for the walk back.", "خذ مي، وخلّي طاقة لمشوار الرجعة."]],
    },
    "wadi-rum": {
      photo: ["wadi-rum.jpg", "Red sand and sandstone mountains in Wadi Rum", "رمل أحمر وجبال صخرية بوادي رم", "Daniel Case", "Mountain_in_Wadi_Rum,_Jordan.jpg", BY_SA_4],
      story: [["Where the desert goes quiet", "لما الصحراء بتسكت"],
        ["Red sand, tall rock and a sky with nothing in the way. A mountain that looks close can be a whole valley away. Your Bedouin host knows them all by name. When the sun goes down, the tea is ready, the fire is low and the stars take over.", "رمل أحمر وصخر عالي وسما ما بيسدّها إشي. الجبل اللي بتشوفه قريب ممكن يكون بينك وبينه وادي كامل. ومضيفك البدوي بيعرفهم كلهم بالاسم. ولما تغيب الشمس، الشاي جاهز والنار هادية والنجوم بتستلم الباقي."]],
      route: [[["Meet your host", "التقِ بمضيفك"], ["Agree on the stops before you set out.", "اتفقوا عالوقفات قبل ما تتحركوا."]],
        [["Rocks and dunes", "الصخور والكثبان"], ["Get out of the jeep and walk on the sand.", "انزل من الجيب وامشِ عالرمل."]],
        [["Sunset and tea", "الغروب والشاي"], ["Sit down and let the colours change.", "اقعد وخلّي الألوان تتغيّر لحالها."]]],
      tips: [["Bring a warm layer. The desert is cold after sunset.", "خذ إشي دافي، الصحراء بتبرد بعد المغرب."], ["Ask what the trip includes: food, tent and transport.", "اسأل شو بتشمل الطلعة: الأكل والخيمة والنقل."]],
    },
    aqaba: {
      photo: ["chapters/aqaba.jpg", "The clear water of the Red Sea in Aqaba", "مي البحر الأحمر الصافية بالعقبة", "Khaled", "Aqaba_(71).jpg", BY_SA_4],
      story: [["Jordan’s window on the sea", "شباك الأردن عالبحر"],
        ["After the desert, the blue is almost a surprise. Boats rest on clear water and brown mountains stand behind the town. Put your face under the surface and there is a second city: coral, small bright fish and perfect quiet.", "بعد الصحراء، الأزرق بيفاجئك. قوارب نايمة عالمي الصافية، وجبال بنّية واقفة ورا المدينة. نزّل وجهك تحت المي وبتلاقي مدينة ثانية: مرجان وسمك صغير ملوّن وهدوء كامل."]],
      route: [[["The waterfront", "الكورنيش"], ["Walk by the boats early in the day.", "تمشّى عند القوارب أول النهار."]],
        [["Under the water", "تحت المي"], ["Go snorkelling with a local guide.", "جرّب السنوركل مع دليل محلي."]],
        [["Fish for lunch", "غدا سمك"], ["Try sayadieh, rice and fish the Aqaba way.", "جرّب الصيادية، رز وسمك عالطريقة العقباوية."]]],
      tips: [["Never step on the coral. It is alive.", "لا تدوس عالمرجان، هو كائن حي."], ["Summer is very hot. Swim in the morning or late afternoon.", "الصيف حامي كثير، فاسبح الصبح أو العصر."]],
    },
    pella: {
      photo: ["chapters/pella-editorial.webp", "The church columns of Pella", "عواميد الكنيسة بطبقة فحل", "Freedom’s Falcon", "Pella_Jordan_004.jpg", BY_SA_4],
      story: [["The quiet city above the valley", "المدينة الهادية فوق الغور"],
        ["Few visitors come to Pella, and that is its gift. White columns stand in the grass and the Jordan Valley spreads out below. Many peoples lived on this hill, one after another. Today you may have it almost to yourself.", "قليل اللي بيوصلوا طبقة فحل، وهاي أحلى ميزة فيها. عواميد بيضا واقفة بين العشب، ووادي الأردن مفروش تحتك. ناس كثير سكنوا هالتلة، ناس بعد ناس. واليوم ممكن تكون فيها تقريبًا لحالك."]],
      route: [[["The valley view", "مطلّ الغور"], ["Begin above the site and see it all at once.", "ابدأ من فوق وشوف الموقع كله مرة وحدة."]],
        [["The columns", "العواميد"], ["Walk between the remains of the old church.", "امشِ بين بقايا الكنيسة القديمة."]],
        [["A quiet stop", "وقفة هادية"], ["Sit on the grass and listen to the valley.", "اقعد عالعشب واسمع صوت الغور."]]],
      tips: [["Spring is the best time, when the hills are green.", "الربيع أحلى وقت، والتلال خضرا."], ["Bring water and snacks. There are few shops nearby.", "خذ مي وأكل خفيف، الدكاكين قليلة حواليها."]],
    },
    azraq: {
      photo: ["chapters/azraq-editorial.webp", "Birds above a pool in the Azraq Wetland Reserve", "طيور فوق بركة بمحمية الأزرق المائية", "Joe Roe", "Azraq_Wetland_Reserve,_May_2017.jpg", BY_SA_4],
      story: [["Water in the middle of the desert", "مي بنص الصحراء"],
        ["You drive through dry, open land, and then there are reeds, still water and wings. Azraq is a resting place for birds that cross whole continents. Stand quietly for a minute and the oasis begins to move around you.", "بتسوق بأرض ناشفة ومفتوحة، وفجأة قصب ومي ساكنة وجناحات. الأزرق استراحة لطيور بتقطع قارات كاملة. وقف ساكت دقيقة، وبتبلّش الواحة تتحرك حواليك."]],
      route: [[["The wetland path", "ممشى المحمية"], ["Follow the path beside the pools and the reeds.", "امشِ عالممشى جنب البرك والقصب."]],
        [["The birds", "الطيور"], ["Wait quietly and look across the water.", "استنّى بهدوء وتطلّع عالمي."]],
        [["Azraq Castle", "قلعة الأزرق"], ["End at the black basalt castle in the town.", "اختمها بالقلعة البازلتية السودا بالبلدة."]]],
      tips: [["Come early or late in the day, when the birds are active.", "تعال أول النهار أو آخره، الطيور بتكون نشيطة."], ["Bring binoculars if you have them.", "إذا عندك منظار، جيبه معك."]],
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
  const arrival = chapter.querySelector(".jordan-arrival-line");

  const page = document.createElement("div");
  page.className = "container jordan-place";
  page.innerHTML = `
    <a class="jordan-place__back" href="jordan-narrative.html#${slug}"><span aria-hidden="true"></span><b></b></a>
    <header class="jordan-place__hero">
      <figure><img decoding="async"><figcaption></figcaption></figure>
      <div class="jordan-place__name"><h1></h1></div>
    </header>
    <div data-user-content>
      <section class="jordan-place__story"><h2></h2><p></p></section>
      <section class="jordan-place__route"><h2></h2><ol></ol></section>
      <section class="jordan-place__tips"><h2></h2><ul></ul></section>
    </div>
    <nav class="jordan-place__next"><a class="jordan-place__offers" href="/jordan/offers?chapter=${slug}"></a></nav>`;
  const find = (selector) => page.querySelector(selector);

  const heading = find("h1");
  heading.append(...placeName.childNodes);
  heading.dataset.pageTitle = placeName.dataset.placeName + " · Roamly";
  if (placeName.dataset.i18n) heading.dataset.i18n = placeName.dataset.i18n;
  heading.after(arrival);

  const [file, english, arabicText, author, source, licence] = guide.photo;
  const photo = find("img");
  photo.src = "/shared/assets/img/jordan/" + file;
  const credit = find("figcaption");
  credit.dataset.userContent = "";
  for (const [text, link] of [[author, "https://commons.wikimedia.org/wiki/File:" + encodeURIComponent(source)], licence]) {
    const anchor = document.createElement("a");
    anchor.href = link;
    anchor.textContent = text;
    if (credit.childNodes.length) credit.append(" · ");
    credit.append(anchor);
  }

  const nextLink = document.createElement("a");
  if (next) {
    nextLink.className = "jordan-place__more";
    nextLink.href = "jordan-narrative.html?place=" + next.id;
    find("nav").append(nextLink);
  }
  main.replaceChildren(page);

  const I = window.RoamlyI18n;
  function localize() {
    const arabic = I?.language === "ar";
    const locale = arabic ? 1 : 0;
    const items = (list, build) => list.map((entry) => { const item = document.createElement("li"); build(item, entry); return item; });
    find(".jordan-place__back span").textContent = arabic ? "→" : "←";
    find(".jordan-place__back b").textContent = arabic ? "ارجع للسردية الأردنية" : "Back to the Jordanian Narrative";
    photo.alt = arabic ? arabicText : english;
    find(".jordan-place__story h2").textContent = guide.story[0][locale];
    find(".jordan-place__story p").textContent = guide.story[1][locale];
    find(".jordan-place__route h2").textContent = arabic ? "امشِها بثلاث محطات" : "Walk it in three stops";
    find("ol").replaceChildren(...items(guide.route, (item, [name, copy]) => {
      const title = document.createElement("h3");
      const text = document.createElement("p");
      title.textContent = name[locale];
      text.textContent = copy[locale];
      item.append(title, text);
    }));
    find(".jordan-place__tips h2").textContent = arabic ? "قبل ما تطلع" : "Before you go";
    find("ul").replaceChildren(...items(guide.tips, (item, copy) => { item.textContent = copy[locale]; }));
    find(".jordan-place__offers").textContent = arabic ? "شوف عروض هالمكان" : "See offers for this place";
    if (next) {
      const name = I?.translate?.(nextName.textContent) || nextName.textContent;
      nextLink.textContent = (arabic ? "المحطة الجاي: " : "Next place: ") + name;
    }
  }
  document.addEventListener("roamly:languagechange", localize);
  localize();
})();
