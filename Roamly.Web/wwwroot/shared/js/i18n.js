(function () {
  "use strict";
  const pairs = {
    home: ["Home", "الرئيسية"],
    jordan: ["The Jordanian Narrative", "الحكاية الأردنية"],
    global: ["Jordan Trip Planner", "مخطّط رحلة الأردن"],
    community: ["Community", "المجتمع"],
    destinations: ["Destinations", "الوجهات"],
    pricing: ["Pricing", "الأسعار"],
    about: ["About Us", "من نحن"],
    contact: ["Contact Us", "تواصل معنا"],
    contactJourneyHelp: ["We're Here to Help Your Journey", "هون عشان نساعدك برحلتك"],
    plannerShowDay: ["Show", "عرض"],
    plannerHideDay: ["Hide", "إخفاء"],
    continue: ["Continue", "متابعة"],
    jordanKicker: ["THE JORDANIAN NARRATIVE", "الحكاية الأردنية"],
    jordanTitle: ["Some places stay with you.", "أماكن تبقى في القلب."],
    jordanToIrbid: ["From Ajloun’s wooded hills, we head into the heart of Irbid.", "من تلال عجلون الخضراء، منكمّل طريقنا لقلب إربد."],
    irbidCity: ["Irbid", "إربد"],
    irbidHeadline: ["A morning in the heart of the north", "صباح في قلب الشمال"],
    irbidStory: [
      "Start at Dar Al-Saraya, where an old Ottoman building now houses an archaeological museum. Take your time with the stone arches before heading back into the streets of downtown Irbid.",
      "ابدأ من دار السرايا، المبنى العثماني القديم اللي صار اليوم متحفًا للآثار. خذ وقتك بين الأقواس الحجرية، وبعدين ارجع لشوارع وسط إربد.",
    ],
    irbidWalk: [
      "Leave an hour to wander the market. Stop for coffee, follow the shopfronts, and let the city set the pace for the rest of your morning.",
      "خلّي ساعة للمشي بالسوق. خذ قهوة، تمشّى بين المحلّات، وخلّي المدينة تحدّد إيقاع باقي الصبح.",
    ],
    irbidDeparture: ["From the streets of Irbid, we head west to the wide horizons of Umm Qais.", "من شوارع إربد منطلع غرب، على أفق أم قيس الواسع."],
    review: ["Review", "مراجعة"],
    itinerary: ["Itinerary", "برنامج رحلة"],
    yourStory: ["Your story", "حكايتك"],
    day: ["Day", "اليوم"],
    book: ["Book Entire Plan", "احجز الخطة كاملة"],
    experience: ["Book Experience & Pay", "احجز التجربة وادفع"],
    perPerson: ["per traveler", "لكل مسافر"],
    close: ["Close", "إغلاق"],
    like: ["Like", "أعجبني"],
    save: ["Save itinerary", "احفظ الرحلة"],
  };
  Object.assign(pairs, {
    experiences: ["Experiences", "التجارب"],
    signIn: ["Sign In", "تسجيل الدخول"],
    menu: ["Menu", "القائمة"],
    skip: ["Skip to content", "تجاوز إلى المحتوى"],
    quick: ["Quick Links", "روابط سريعة"],
    top: ["Top Destinations", "أبرز الوجهات"],
    support: ["Support", "الدعم"],
    deals: ["Packages & Deals", "الباقات والعروض"],
    faq: ["FAQs", "الأسئلة الشائعة"],
    guide: ["Booking Guide", "دليل الحجز"],
    terms: ["Terms & Conditions", "الشروط والأحكام"],
    privacy: ["Privacy Policy", "سياسة الخصوصية"],
    newsletter: ["Subscribe to our newsletter", "اشترك في نشرتنا"],
    newsletterLead: [
      "Get exclusive deals, AI travel tips, and destination inspiration straight to your inbox.",
      "احصل على عروض حصرية ونصائح للسفر وإلهام لوجهتك القادمة.",
    ],
    subscribe: ["Subscribe", "اشترك"],
    emailAddress: ["Email address", "البريد الإلكتروني"],
    companion: ["Roamly is your travel companion", "روملي رفيق سفرك"],
    profile: ["My Profile", "ملفي الشخصي"],
    myTrips: ["My Itineraries", "رحلاتي"],
    settings: ["Account Settings", "إعدادات الحساب"],
    logout: ["Log Out", "تسجيل الخروج"],
    overview: ["Overview", "نظرة عامة"],
    requests: ["Booking requests", "طلبات الحجز"],
    business: ["Business profile", "ملف الشركة"],
    hiking: ["Hiking & Trail Companies", "شركات المشي والمسارات"],
    equipment: ["Outdoor Equipment Rentals", "تأجير المعدات الخارجية"],
    sports: ["Water & Adventure Sports", "الرياضات المائية والمغامرات"],
    reserves: ["Nature Reserves & Campsites", "المحميات والمخيمات"],
    transport: ["Specialized Transport", "النقل المتخصص"],
    mainSite: ["Main site", "الموقع الرئيسي"],
    addService: ["Add service", "إضافة خدمة"],
    edit: ["Edit", "تعديل"],
    delete: ["Delete", "حذف"],
    saveService: ["Save service", "احفظ الخدمة"],
    cancel: ["Cancel", "إلغاء"],
    published: ["Published", "منشور"],
    draft: ["Draft", "مسودة"],
    pendingLabel: ["Pending", "قيد الانتظار"],
    confirmed: ["Confirmed", "مؤكد"],
    completed: ["Completed", "مكتمل"],
  });
  Object.assign(pairs, {
    supplierIntegration: ["Your services → traveler itineraries", "خدماتك ← برامج المسافرين"],
    supplierIntegrationLead: [
      "Published services with a price and destination or meeting point appear in matching concierge plans. Booking requests arrive in your existing inbox.",
      "تظهر الخدمات المنشورة ذات السعر والوجهة أو نقطة اللقاء في خطط السفر المطابقة. تصلك طلبات الحجز في صندوقك الحالي.",
    ],
  });
  const initialLanguage = document.documentElement.dataset.pageLanguage || document.documentElement.lang;
  let lang = initialLanguage === "ar" ? "ar" : "en";
  try {
    const saved = localStorage.getItem("roamlyLanguage");
    if (saved === "ar" || saved === "en") lang = saved;
  } catch {}
  const localizedContent = "[data-user-content],[data-localized-content],[data-text-en][data-text-ar],.user-name,.profile-name,.user-dropdown__email";
  // Saved words that were written once, in one language. They read in the page's language; everything else people wrote stays as it is.
  const savedTexts = [
    ["Traveler", "مسافر"], ["Supplier", "مزوّد"], ["Agency", "مكتب سياحة"], ["Host", "مضيفة"], ["Local Host", "مضيفة محلية"], ["Travel Agency", "مكتب سياحة وسفر"], ["Admin", "الإدارة"],
    ["Mansaf", "منسف"], ["Maqluba", "مقلوبة"], ["Musakhan", "مسخّن"], ["Zarb", "زرب"], ["Rashoof", "رشوف"], ["Makmoura", "مكمورة"], ["Shish Barak", "شيش برك"],
    ["Galayet Bandora", "قلاية بندورة"], ["Falafel", "فلافل"], ["Hummus", "حمّص"], ["Knafeh", "كنافة"], ["Sesame Kaak", "كعك سمسم"],
    ["Ajloun maqluba", "مقلوبة عجلون", "مقلوبة عجلون · Ajloun maqluba"], ["Maqluba in As-Salt", "مقلوبة في السلط"],
    ["Maqluba for the Ajloun itinerary", "مقلوبة لبرنامج عجلون"], ["Maqluba with a Local Host — Ajloun Day Trip", "مقلوبة عند مضيفة محلية، يوم في عجلون"],
    ["Ask guests about allergies before the visit.", "اسأل الضيوف عن الحساسية قبل الزيارة."], ["Confirm dietary needs in the request thread.", "أكّد احتياجات الأكل بمحادثة الطلب."],
    ["Please confirm the ingredients before approving.", "نرجو تأكيد المكوّنات قبل الموافقة.", "طلب اختبار روملي. نرجو تأكيد المكوّنات قبل الموافقة."],
    ["Traditional cooking and sharing a meal in Ajloun.", "طبخ تقليدي ولمّة على السفرة في عجلون."], ["Petra · a view from the rose-red city", "البتراء · إطلالة من المدينة الوردية"],
    ...[["Jerash", "جرش"], ["Ajloun", "عجلون"], ["Madaba", "مادبا"], ["Petra", "البتراء"], ["Wadi Rum", "وادي رم"], ["Amman", "عمّان"], ["the Dead Sea", "البحر الميت"], ["Dana", "ضانا"], ["Aqaba", "العقبة"]]
      .map(([place, arabic]) => ["4-star hotel in " + place, "فندق ٤ نجوم في " + arabic]),
  ];
  const savedIndex = new Map(savedTexts.flatMap(row => row.map(text => [text.toLowerCase(), row])));
  function saved(text) {
    const row = savedIndex.get(text.trim().toLowerCase());
    return row ? row[lang === "ar" ? 1 : 0] : text;
  }
  function t(key) {
    return pairs[key]?.[lang === "ar" ? 1 : 0] || key;
  }
  const normalize = (value) => String(value).replace(/\s+/g, " ").trim();
  const messages = new Map(
    Object.entries(window.ROAMLY_AR || {}).map(([en, ar]) => [normalize(en), ar]),
  );
  for (const values of Object.values(pairs)) messages.set(normalize(values[0]), values[1]);
  const reverse = new Map([...messages].map(([en, ar]) => [normalize(ar), en]));
  const textRecords = new WeakMap(),
    attributeRecords = new WeakMap();
  let observer,
    applying = false;
  const escapeRegExp = (value) =>
    Array.from(value, (c) =>
      [46, 42, 43, 63, 94, 36, 123, 125, 40, 41, 124, 91, 93, 92].includes(c.charCodeAt(0))
        ? String.fromCharCode(92) + c
        : c,
    ).join("");
  const phrases = [...messages.keys()]
    .filter((key) => key.length > 2 && /[A-Za-z]/.test(key) && !/@|https?:/.test(key))
    .sort((a, b) => b.length - a.length);
  const phrasePattern = new RegExp(
    "(?<![A-Za-z])(?:" + phrases.map(escapeRegExp).join("|") + ")(?![A-Za-z])",
    "gi",
  );
  const insensitive = new Map([...messages].map(([en, ar]) => [en.toLowerCase(), ar]));
  let titleSource = document.title;
  function translate(value) {
    const source = normalize(value);
    if (lang !== "ar") return value;
    const exact = messages.get(source) || insensitive.get(source.toLowerCase());
    const range = source.match(/^Showing (\d+) of (\d+)$/i);
    let output =
      exact || (range ? "عرض " + range[1] + " من " + range[2] : source.replace(phrasePattern, (match) => insensitive.get(match.toLowerCase()) || match));
    if (
      !exact &&
      /^(?:[A-Za-z]+, )?[A-Za-z]{3,9} \d{1,2}(?:, \d{4})?(?:, \d{1,2}:\d{2} [AP]M)?$/.test(source)
    ) {
      const hasYear = /\d{4}/.test(source),
        date = new Date(hasYear ? source : source + " 2000");
      if (!isNaN(date.getTime()))
        output = new Intl.DateTimeFormat("ar-JO", {
          month: "short",
          day: "numeric",
          ...(hasYear ? { year: "numeric" } : {}),
          ...(/:[0-9]{2}/.test(source) ? { hour: "numeric", minute: "2-digit" } : {}),
        }).format(date);
    }
    if (!/https?:|@|[a-z0-9]+-[a-f0-9]{8}/i.test(source))
      output = output
        .replace(/\bAM\b/g, "ص")
        .replace(/\bPM\b/g, "م")
        .replace(/[0-9]/g, (digit) => "٠١٢٣٤٥٦٧٨٩"[Number(digit)]);
    return (/^\s/.test(value) ? " " : "") + output + (/\s$/.test(value) ? " " : "");
  }
  // Prices are stored and paid in Jordanian dinars. In another currency they are worked out from the day's rate, for reading.
  const currencyMenu = document.querySelector("[data-currency]");
  const currency = { code: currencyMenu?.dataset.code || "JOD", rate: Number(currencyMenu?.dataset.rate), dollar: Number(currencyMenu?.dataset.dollar) };
  // In dinars only dollar amounts change; in another currency both do.
  const home = currency.code === "JOD";
  currency.active = currency.rate > 0 && (!home || currency.dollar > 0);
  currency.digits = home ? 2 : currency.active ? new Intl.NumberFormat("en", { style: "currency", currency: currency.code }).resolvedOptions().maximumFractionDigits : 3;
  function currencyName(code, language) {
    try { return new Intl.DisplayNames([language === "ar" ? "ar" : "en"], { type: "currency" }).of(code); } catch { return code; }
  }
  function money(text, exact) {
    if (!currency.active) return text;
    return text.replace(/(\d[\d,]*(?:\.\d+)?)\s*(JOD|USD)(?![A-Za-z])/g, (match, number, code) => {
      if (code === currency.code) return match;
      const rate = code === "JOD" ? currency.rate : currency.dollar > 0 ? currency.rate / currency.dollar : 0;
      if (!rate) return match;
      const value = Number(number.replace(/,/g, "")) * rate;
      // Whole dinars are written without decimals, like the other prices on the site.
      const digits = home && Math.round(value * 100) % 100 === 0 ? 0 : currency.digits;
      const amount = value.toLocaleString("en-US", { minimumFractionDigits: digits, maximumFractionDigits: digits });
      const shown = amount + " " + (lang === "ar" && !home ? currencyName(currency.code, "ar") : currency.code);
      // Where money is paid or was paid, the dinar amount stays and the other currency follows it.
      return exact ? match + " (≈ " + shown + ")" : shown;
    });
  }
  // The chosen currency follows each amount the assistant names: dinars, or a fee in dollars when dinars are chosen.
  const answered = new WeakMap();
  function priceAnswers() {
    if (!currency.active) return;
    document.querySelectorAll(".chat__message:not(.chat__message--user):not(.chat__message--me), .roamly-ai-bubble:not(.roamly-ai-bubble--me)").forEach(answer => {
      const walker = document.createTreeWalker(answer, NodeFilter.SHOW_TEXT);
      while (walker.nextNode()) {
        const node = walker.currentNode;
        if (answered.get(node) === node.nodeValue || node.nodeValue.includes("≈")) continue;
        const named = home ? /(\d[\d,]*(?:\.\d+)?)\s*(?:USD|دولار(?: أمريكي)?)/g : /(\d[\d,]*(?:\.\d+)?)\s*(?:JOD|د\.أ\.?|دينار(?: أردني)?)/g;
        const priced = node.nodeValue.replace(named, (match, number) => {
          const amount = (Number(number.replace(/,/g, "")) * (home ? 1 / currency.dollar : currency.rate)).toLocaleString("en-US", { maximumFractionDigits: currency.digits });
          return match + " (≈ " + amount + " " + (/[A-Z]/.test(match) ? currency.code : home ? "د.أ." : currencyName(currency.code, "ar")) + ")";
        });
        answered.set(node, priced);
        if (priced !== node.nodeValue) node.nodeValue = priced;
      }
    });
  }
  function apply() {
    if (applying) return;
    applying = true;
    if (observer) observer.disconnect();
    document.documentElement.lang = lang;
    document.documentElement.dir = lang === "ar" ? "rtl" : "ltr";
    const page = document.querySelector("[data-page-title]");
    const pageTitle = page?.dataset.pageTitle || titleSource;
    document.title = lang === "ar" ? (page?.dataset.pageTitleAr || translate(pageTitle)) : pageTitle;
    for (const values of Object.values(pairs)) {
      messages.set(normalize(values[0]), values[1]);
      reverse.set(normalize(values[1]), values[0]);
    }
    document.querySelectorAll("[data-i18n]").forEach((el) => {
      if (!el.closest(localizedContent) && pairs[el.dataset.i18n] && el.textContent !== t(el.dataset.i18n))
        el.textContent = t(el.dataset.i18n);
    });
    document
      .querySelectorAll("option:not([value])")
      .forEach((el) =>
        el.setAttribute("value", reverse.get(normalize(el.textContent)) || el.textContent),
      );
    document.querySelectorAll("option[data-option-ar][data-option-en]").forEach(option => {
      const label = saved(lang === "ar" ? option.dataset.optionAr : option.dataset.optionEn).split(" · ").map(saved).join(" · ");
      if (option.textContent !== label) option.textContent = label;
    });
    document.querySelectorAll("[data-text-en][data-text-ar]").forEach(el => {
      const label = saved(lang === "ar" ? el.dataset.textAr : el.dataset.textEn);
      if (el.textContent !== label) el.textContent = label;
    });
    document.querySelectorAll("[data-user-content],[data-user-content] bdi,.user-name").forEach(el => {
      if (el.childElementCount || el.isContentEditable) return;
      const text = el.textContent.trim(), label = saved(text);
      if (label !== text) el.textContent = label;
    });
    priceAnswers();
    const walker = document.createTreeWalker(document.body, NodeFilter.SHOW_TEXT);
    const nodes = [];
    while (walker.nextNode()) nodes.push(walker.currentNode);
    for (const node of nodes) {
      const parent = node.parentElement;
      if (
        !parent ||
        parent.closest(
          "script,style,textarea,option[data-option-ar],[data-language]," + localizedContent,
        )
      )
        continue;
      const current = node.nodeValue;
      if (!current.trim()) continue;
      let record = textRecords.get(node);
      if (!record || current !== record.rendered) {
        record = { source: reverse.get(normalize(current)) || current, rendered: current };
        textRecords.set(node, record);
      }
      const priced = money(record.source, parent.closest("[data-money-exact]") !== null);
      const output = lang === "ar" ? translate(priced) : priced;
      if (current !== output) node.nodeValue = output;
      record.rendered = output;
    }
    document
      .querySelectorAll(
        "[placeholder],[title],[aria-label],[alt],[data-i18n-placeholder],[data-i18n-aria-label]",
      )
      .forEach((el) => {
        if (el.closest(localizedContent)) return;
        let records = attributeRecords.get(el);
        if (!records) {
          records = {};
          attributeRecords.set(el, records);
        }
        for (const attr of ["placeholder", "title", "aria-label", "alt"]) {
          if (!el.hasAttribute(attr)) continue;
          const current = el.getAttribute(attr);
          let rec = records[attr];
          if (!rec || rec.rendered !== current)
            rec = records[attr] = {
              source: reverse.get(normalize(current)) || current,
              rendered: current,
            };
          const key = el.getAttribute("data-i18n-" + attr);
          const output = key && pairs[key] ? t(key) : lang === "ar" ? translate(rec.source) : rec.source;
          if (output !== current) el.setAttribute(attr, output);
          rec.rendered = output;
        }
      });
    document
      .querySelectorAll("[data-language]")
      .forEach((el) => {
        el.setAttribute("aria-pressed", String(el.dataset.language === lang));
        // Each language is written in its own script, so its readers always find it.
        const label = el.dataset.language === "ar" ? "العربية" : "English";
        if (el.textContent !== label) el.textContent = label;
        el.lang = el.dataset.language;
      });
    document.querySelectorAll("[data-language-short]").forEach((el) => { el.textContent = lang === "ar" ? "ع" : "EN"; });
    if (observer)
      observer.observe(document.body, {
        childList: true,
        subtree: true,
        characterData: true,
        attributes: true,
        attributeFilter: ["placeholder", "title", "aria-label", "alt"],
      });
    applying = false;
  }
  window.RoamlyI18n = {
    t,
    apply,
    translate,
    money,
    get language() {
      return lang;
    },
    dictionary: pairs,
  };
  const nativeErrors = new WeakSet();
  document.addEventListener("invalid", (event) => {
    const field = event.target;
    if (!field.validity || field.validity.customError) return;
    const issue = field.validity;
    const source = issue.valueMissing ? "This field is required."
      : issue.typeMismatch && field.type === "email" ? "Enter a valid email address."
      : issue.typeMismatch && field.type === "url" ? "Enter a valid link."
      : issue.rangeUnderflow || issue.rangeOverflow ? "Enter a value within the allowed range."
      : "Check the value in this field.";
    field.setCustomValidity(translate(source));
    nativeErrors.add(field);
  }, true);
  function clearNativeError(field) {
    if (!nativeErrors.has(field)) return;
    field.setCustomValidity("");
    nativeErrors.delete(field);
  }
  document.addEventListener("input", event => clearNativeError(event.target));
  document.addEventListener("change", event => clearNativeError(event.target));
  document.addEventListener("roamly:languagechange", () => {
    document.querySelectorAll("input,select,textarea").forEach(clearNativeError);
  });

  let scheduled = false;
  observer = new MutationObserver(() => {
    if (!scheduled) {
      scheduled = true;
      queueMicrotask(() => {
        scheduled = false;
        apply();
      });
    }
  });
  const navKeys = {
    Home: "home",
    "AI Planner": "global",
    Destinations: "destinations",
    Pricing: "pricing",
    "About Us": "about",
    "Contact Us": "contact",
    Community: "community",
  };
  document.querySelectorAll(".site-nav a").forEach((a) => {
    const key = navKeys[a.textContent.trim()];
    if (key) a.dataset.i18n = key;
  });
  const host =
    document.querySelector(".site-header__inner") ||
    document.querySelector(".workspace-topbar, .workspace-navigation .topbar") ||
    document.querySelector(".topbar-right") ||
    document.body;
  // Guests have the language inside the bar's language and currency button.
  if (host && !document.querySelector("[data-locale-menu]")) {
    const toggle = document.createElement("div");
    toggle.className = "rx-languages" + (host === document.body ? " rx-languages--floating" : "");
    toggle.setAttribute("aria-label", "Language");
    toggle.innerHTML =
      '<button type="button" data-language="en" lang="en">English</button><button type="button" data-language="ar" lang="ar">عربي</button>';
    host.append(toggle);
  }
  document.addEventListener("click", (e) => {
    const b = e.target.closest?.("button[data-language]");
    if (!b) return;
    lang = b.dataset.language;
    try {
      localStorage.setItem("roamlyLanguage", lang);
    } catch {}
    apply();
    document.dispatchEvent(new Event("roamly:languagechange"));
  });
  window.addEventListener("storage", (event) => {
    if (event.key !== "roamlyLanguage" || !["ar", "en"].includes(event.newValue) || event.newValue === lang) return;
    lang = event.newValue;
    apply();
    document.dispatchEvent(new Event("roamly:languagechange"));
  });
  // Emails follow the language the site is read in.
  const reader = document.querySelector("[data-session-identity]")?.dataset.sessionIdentity;
  function keepLanguage() {
    if (!reader) return;
    const choice = reader + ":" + lang;
    try {
      if (localStorage.getItem("roamlyMailLanguage") === choice) return;
      fetch("/account/language/" + lang, { method: "POST", headers: { "X-Requested-With": "Roamly" } })
        .then(reply => { if (reply.status === 204) localStorage.setItem("roamlyMailLanguage", choice); }).catch(() => {});
    } catch {}
  }
  keepLanguage();
  document.addEventListener("roamly:languagechange", keepLanguage);
  if (currencyMenu) {
    const common = "JOD USD EUR GBP SAR AED KWD QAR EGP TRY".split(" ");
    const more = ("BHD OMR ILS IQD LBP SYP YER MAD TND DZD LYD SDG CAD AUD NZD CHF CNY JPY KRW INR PKR BDT LKR IDR MYR SGD THB PHP VND HKD TWD IRR ZAR NGN KES GHS UGX TZS ETB " +
      "BRL MXN ARS CLP COP PEN UYU PLN CZK HUF RON BGN SEK NOK DKK ISK RUB UAH GEL AZN AMD KZT UZS NPR AFN MVR MUR XOF XAF XCD XPF ALL BAM RSD MKD MDL BYN DOP CRC GTQ HNL NIO PAB " +
      "BOB PYG JMD TTD BBD BSD BZD FJD PGK KHR LAK MMK MOP MNT MZN AOA ZMW MWK RWF BIF DJF SOS MRU GMD GNF CVE MGA NAD BWP SCR KMF TJS TMT KGS").split(" ");
    // Words people type that are not in the currency's own name.
    const nicknames = { USD: "america usa united states امريكا الولايات المتحدة", GBP: "uk britain england sterling بريطانيا انجلترا استرليني", EUR: "europe germany france italy spain اوروبا المانيا فرنسا ايطاليا اسبانيا",
      AED: "uae dubai emirates دبي", SAR: "ksa saudi", TRY: "turkey تركيا", CNY: "china rmb", CHF: "switzerland سويسرا", JPY: "japan" };
    const plain = (text) => text.toLowerCase().normalize("NFD").replace(/[\u0300-\u036f\u064b-\u0655\u0640]/g, "").replace(/[أإآ]/g, "ا").replace(/ى/g, "ي").replace(/ة/g, "ه").trim();
    // "السعودية" also finds "ريال سعودي".
    const stem = (word) => { const short = word.replace(/^ال/, "").replace(/[اه]$/, ""); return short.length > 2 ? short : word; };
    const search = currencyMenu.querySelector("input");
    const list = currencyMenu.querySelector("ul");
    const none = currencyMenu.querySelector("[data-currency-none]");
    const words = new Map([...common, ...more].map((code) => [code, plain([code, currencyName(code, "en"), currencyName(code, "ar"), nicknames[code] || ""].join(" "))]));
    let active = -1;
    const options = () => [...list.querySelectorAll("[role=option]")];
    const mark = (index) => {
      const rows = options();
      active = rows.length ? Math.max(0, Math.min(index, rows.length - 1)) : -1;
      rows.forEach((row, at) => row.classList.toggle("is-active", at === active));
      if (active < 0) return search.removeAttribute("aria-activedescendant");
      search.setAttribute("aria-activedescendant", rows[active].id);
      const row = rows[active];
      if (row.offsetTop < list.scrollTop) list.scrollTop = row.offsetTop;
      else if (row.offsetTop + row.offsetHeight > list.scrollTop + list.clientHeight) list.scrollTop = row.offsetTop + row.offsetHeight - list.clientHeight;
    };
    const line = (code) => {
      const row = document.createElement("li");
      row.id = "currency-" + code;
      row.dataset.code = code;
      row.dataset.userContent = "";
      row.setAttribute("role", "option");
      row.setAttribute("aria-selected", String(code === currency.code));
      const name = document.createElement("span"), short = document.createElement("b");
      name.textContent = currencyName(code, lang);
      short.textContent = code;
      row.append(name, short);
      return row;
    };
    const heading = (en, ar) => {
      const row = document.createElement("li");
      row.className = "currency-picker__group";
      row.dataset.userContent = "";
      row.setAttribute("role", "presentation");
      row.textContent = lang === "ar" ? ar : en;
      return row;
    };
    const fill = () => {
      const byName = (a, b) => currencyName(a, lang).localeCompare(currencyName(b, lang), lang);
      const asked = plain(search.value).split(/\s+/).filter(Boolean);
      if (!asked.length) {
        list.replaceChildren(heading("Most used", "الأكثر استخدامًا"), ...common.map(line), heading("All currencies", "كل العملات"), ...[...more].sort(byName).map(line));
      } else {
        const found = [...words.keys()].filter((code) => asked.every((word) => words.get(code).includes(word) || words.get(code).includes(stem(word))));
        // The code itself comes first, then the most used currencies.
        found.sort((a, b) => (b.toLowerCase() === asked[0]) - (a.toLowerCase() === asked[0]) || common.includes(b) - common.includes(a) || byName(a, b));
        list.replaceChildren(...found.map(line));
      }
      none.hidden = options().length > 0;
      list.hidden = !none.hidden;
      list.scrollTop = 0;
      mark(asked.length ? 0 : -1);
      if (!asked.length) { active = -1; options().forEach((row) => row.classList.remove("is-active")); search.removeAttribute("aria-activedescendant"); }
    };
    const choose = (code) => {
      document.cookie = "roamly.currency=" + code + ";path=/;max-age=31536000;samesite=lax";
      location.reload();
    };
    fill();
    document.addEventListener("roamly:languagechange", fill);
    search.addEventListener("input", fill);
    search.addEventListener("keydown", (event) => {
      if (event.key === "ArrowDown" || event.key === "ArrowUp") {
        event.preventDefault();
        mark(active + (event.key === "ArrowDown" ? 1 : -1));
      } else if (event.key === "Enter") {
        event.preventDefault();
        if (active >= 0) choose(options()[active].dataset.code);
      }
    });
    list.addEventListener("click", (event) => {
      const row = event.target.closest("[role=option]");
      if (row) choose(row.dataset.code);
    });
    const holder = currencyMenu.closest("[data-currency-holder]");
    holder?.addEventListener("toggle", () => {
      if (!holder.open) { if (search.value) { search.value = ""; fill(); } return; }
      // On a phone the keyboard opens only when the person touches the search.
      if (matchMedia("(hover: hover)").matches) search.focus({ preventScroll: true });
    });
  }
  const localeMenu = document.querySelector("[data-locale-menu]");
  if (localeMenu) {
    document.addEventListener("click", (event) => { if (!localeMenu.contains(event.target)) localeMenu.open = false; });
    localeMenu.addEventListener("keydown", (event) => {
      if (event.key !== "Escape") return;
      localeMenu.open = false;
      localeMenu.querySelector("summary").focus();
    });
  }
  if (currency.active && !home) document.querySelectorAll("[data-currency-note]").forEach(note => { note.hidden = false; });
  apply();
})();

(function loadConcierge() {
    if (document.body?.classList.contains("auth-page") || document.body?.classList.contains("no-concierge") || document.querySelector('script[src*="/concierge.js"]')) return;
    if (!document.querySelector('link[href$="/shared/css/components.css"]')) {
        const styles = document.createElement("link");
        styles.rel = "stylesheet";
        styles.href = "/shared/css/components.css";
        document.head.appendChild(styles);
    }
    const script = document.createElement("script");
    script.src = "/shared/js/concierge.js?v=travel-seal-1";
    document.head.appendChild(script);
})();
