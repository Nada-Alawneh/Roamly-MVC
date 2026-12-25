(function () {
  "use strict";
  const P = window.RoamlyPlatform,
    I = window.RoamlyI18n,
    C = window.RoamlyCommerce;
  if (!P || !I || !C) return;
  const ar = () => I.language === "ar",
    text = (en, arabic) => (ar() ? arabic : en);
  const esc = (value) =>
    String(value ?? "").replace(
      /[&<>"']/g,
      (c) => ({ "&": "&amp;", "<": "&lt;", ">": "&gt;", '"': "&quot;", "'": "&#39;" })[c],
    );
  const usd = (cents) =>
    new Intl.NumberFormat(ar() ? "ar-JO" : "en-US", { style: "currency", currency: "USD" }).format(
      cents / 100,
    );
  const id = () => crypto.randomUUID();
  Object.assign(I.dictionary, {
    experience: ["Book Experience & Pay", "احجز التجربة وادفع"],
    submit: ["Confirm booking request", "تأكيد طلب الحجز"],
  });
  let active = null;
  let selection = new Set();
  let lastValues = null;
  let offers = [];
  let order = "match";
  let minimumRating = 0;
  let providerFilter = "";
  let serviceGroup = "";
  let styleFilter = "";
  let offerStyles = new Map();
  let visibleOfferCount = 3;
  const form = document.querySelector("[data-planner-form]");
  const dayList = document.querySelector("[data-day-list]");
  const summary = document.getElementById("planner-offers");
  const plan = document.querySelector("[data-plan]");
  const offersById = () => new Map(offers.map(({ service, cents }) => [service.id, cents]));
  const selectedTotal = () => {
    const prices = offersById();
    return [...selection].reduce((sum, serviceId) => sum + (prices.get(serviceId) || 0), 0);
  };
  const compareText = (a, b) => String(a || "").localeCompare(String(b || ""), "en");
  const routeName = () => (active.stops || [{ destination: active.destination }]).map((stop) => stop.destination).join(" → ");
  const offerWindow = (service, values = active) => window.RoamlyJourney.offerWindow(service, values, C.matchesPlannerDestination);
  const savedSuppliersKey = () => "roamlyPlannerSavedSuppliers:" + P.email();
  const defaultOfferDate = (service) => offerWindow(service)?.min || active.date;

  function existingTripPayment() {
    return P.read("roamly-market-requests", []).find((booking) =>
      booking.packagePayment && booking.bookingGroupId &&
      booking.tripContext?.itinerary?.id === active.id && booking.travelerEmail === P.email());
  }

  function essentialsForTrip() {
    return window.plannerEssentials(active.travelers, active.preferences, active.days, active.stays, active.rides);
  }
  function renderTripPayment() {
    if (!plan || plan.hidden) return;
    const payment = existingTripPayment();
    const recorded = payment?.packagePayment;
    const essentials = recorded?.externalEstimates || recorded?.essentials || essentialsForTrip();
    const subtotal = essentials.reduce((sum, line) => sum + line.cents, 0);
    const experiences = recorded ? recorded.totalCents - (recorded.externalEstimates ? 0 : subtotal) : selectedTotal();
    const total = subtotal + experiences;
    plan.querySelector("[data-trip-experiences]").textContent = usd(experiences);
    plan.querySelector("[data-trip-combined]").textContent = usd(total);
    plan.querySelector("[data-plan-dates]").textContent = tripDates();
    plan.querySelector('[data-quote="party"]').textContent = active.travelers +
      (active.travelers === 1 ? text(" traveler", " مسافر") : text(" travelers", " مسافرين"));
    const button = plan.querySelector("[data-trip-payment]");
    const canPay = Boolean(payment || selection.size);
    button.hidden = !canPay;
    plan.querySelector("[data-roamly-estimates]").hidden = !canPay;
    const choose = plan.querySelector(".planner-booking-option [data-review-offers]");
    choose.hidden = Boolean(payment || !offers.length);
    choose.textContent = selection.size ? text("Change selected offers", "عدّلي العروض المختارة") : text("Choose supplier offers", "اختاري عروض المزوّدين");
    button.textContent = payment
      ? text("Review trip payment", "راجع دفعة الرحلة")
      : text("Review Roamly payment", "راجعي الدفع عبر روملي");
    const status = plan.querySelector("[data-trip-payment-status]");
    status.textContent = payment ? "" : selection.size
      ? text("Pay for all selected experiences or split the amount with friends.", "ادفعي لكل التجارب المختارة أو قسّمي المبلغ مع أصدقائك.")
      : offers.length ? text("Choose a supplier offer if you’d like to book an experience through Roamly.", "اختاري عرض مزوّد إذا بدك تحجزي تجربة عن طريق روملي.")
        : text("No supplier offers match this trip. You can still view your itinerary.", "ما في عروض مزوّدين بتطابق هالرحلة. بتقدري تشوفي خطة الرحلة.");
    plan.querySelector("[data-trip-estimate-label]").textContent = text("Estimated trip budget", "ميزانية الرحلة التقديرية");
    for (const day of dayList.querySelectorAll(".day-card")) {
      day.querySelector(".planner-day-experiences")?.remove();
      day.querySelector(".day-card__offer-count")?.remove();
      const date = day.querySelector(".day-card__date")?.dateTime;
      if (!date) continue;
      const matches = offers.filter(({ service }) => selection.has(service.id) && active.offerDates[service.id] === date);
      if (!matches.length) continue;
      const count = document.createElement("span");
      count.className = "day-card__offer-count";
      count.textContent = matches.length === 1 ? text("1 selected experience", "تجربة واحدة مختارة") :
        matches.length + " " + text("selected experiences", "تجارب مختارة");
      day.querySelector(".day-card__heading").append(count);
      const section = document.createElement("section");
      section.className = "planner-day-experiences";
      const heading = document.createElement("h4");
      heading.textContent = text("Selected experiences", "التجارب المختارة");
      const list = document.createElement("ul");
      for (const { service } of matches) {
        const item = document.createElement("li");
        const name = document.createElement("span");
        name.dataset.dayExperienceName = "";
        name.textContent = [ar() && service.titleAr ? service.titleAr : service.title, service.supplierName].filter(Boolean).join(" · ");
        const actions = document.createElement("div");
        actions.className = "planner-day-experience-actions";
        for (const [attribute, label] of [["plannerSupplierDetails", text("Supplier details", "تفاصيل المزوّد")],
          ["plannerSupplierChat", text("Quick chat", "محادثة سريعة")]]) {
          const action = document.createElement("button");
          action.type = "button";
          action.className = "btn btn--soft";
          action.dataset[attribute] = service.id;
          action.textContent = label;
          actions.append(action);
        }
        item.append(name, actions);
        list.append(item);
      }
      section.append(heading, list);
      day.querySelector(".day-card__body").append(section);
    }
    const logistics = plan.querySelector("[data-planner-logistics]");
    const preferences = active.preferences || {};
    const preferenceText = (items) => items.filter(Boolean).map((item) => esc(window.RoamlyJourney.translate(String(item)))).join(" · ");
    const details = [
      [text("Route by stop", "المسار حسب المحطّة"), (active.stops || []).map((stop) =>
        esc(stop.destination) + " · " + stop.days + " " + text("days", "أيام")).join(" / ")],
      [text("Accommodation brief", "تفضيلات الإقامة"), preferenceText(
        [preferences.stayStars, preferences.stayDistance, preferences.stayAmenity,
          preferences.stayRooms && preferences.stayRooms + " " + text("rooms", "غرف"),
          preferences.stayBudget && usd(Number(preferences.stayBudget) * 100) + " / " + text("night per room", "الليلة للغرفة")])],
      [text("Transport brief", "تفضيلات المواصلات"), preferenceText(
        [preferences.transportMode, preferences.airportTransfer, preferences.betweenStops,
          preferences.transportBudget && usd(Number(preferences.transportBudget) * 100)])],
    ];
    const stays = (active.stays || []).map((stay) => '<li><strong>' + esc(ar() ? stay.nameAr || stay.name : stay.name) +
      '</strong> · ' + esc(stay.destination) + ' · ' + stay.nights + ' ' + text("nights", "ليالٍ") + ' · ' +
      esc(usd(stay.rate * 100)) + ' / ' + text("room per night", "غرفة بالليلة") + '</li>');
    const rides = (active.rides || []).map((ride) => '<li><strong>' + esc(ar() ? ride.titleAr : ride.title) +
      '</strong> · ' + esc(ride.destination) + ' · ' + esc(usd(ride.total * 100)) + '</li>');
    const lastStop = active.stops?.at(-1)?.destination || active.destination;
    const homeAirport = preferences.departureAirport || active.origin;
    const arrivalAirport = preferences.arrivalAirport || active.destination;
    const returnAirport = preferences.returnAirport || lastStop;
    const routeLegs = [
      [text("Home to departure airport", "من البيت لمطار المغادرة"), preferenceText([homeAirport, preferences.homeTransfer])],
      [text("Outbound flight", "رحلة الذهاب"), esc(homeAirport + " → " + arrivalAirport) + " · " + preferenceText([preferences.flightCabin, preferences.flightBaggage])],
      [text("Arrival airport to your stay", "من مطار الوصول لمكان الإقامة"), preferenceText([arrivalAirport, preferences.airportTransfer])],
      [text("Stay, transport and experiences", "الإقامة والتنقّل والتجارب"), (active.stops || []).map((stop) => esc(stop.destination)).join(" → ") || esc(active.destination)],
      [text("Last stay to departure airport", "من آخر إقامة لمطار العودة"), preferenceText([returnAirport, preferences.airportTransfer])],
      [text("Return flight", "رحلة العودة"), esc(returnAirport + " → " + homeAirport) + " · " + preferenceText([preferences.flightCabin, preferences.flightBaggage])],
      [text("Arrival airport to home", "من مطار الوصول للبيت"), preferenceText([homeAirport, preferences.homeTransfer])],
    ];
    logistics.innerHTML = '<h3>' + text("From home and back", "من البيت والرجعة للبيت") + '</h3><ol class="planner-journey-legs">' +
      routeLegs.map(([heading, detail]) => '<li><strong>' + heading + '</strong><span dir="auto">' + detail.replace(/ · $/, "") + '</span></li>').join("") +
      '</ol><dl>' +
      details.filter(([, value]) => value).map(([label, value]) => '<div><dt>' + label + '</dt><dd>' + value + '</dd></div>').join("") +
      '</dl>' + (stays.length ? '<h4>' + text("Selected hotels", "الفنادق المختارة") + '</h4><ul>' + stays.join("") + '</ul>' : '') +
      (rides.length ? '<h4>' + text("Selected transport", "المواصلات المختارة") + '</h4><ul>' + rides.join("") + '</ul>' : '') +
      '<p>' + text("These are planning estimates. Flight times, airport bookings and provider availability need confirmation.",
        "هاي تقديرات للتخطيط. أوقات الطيران وحجوزات المطار وتوفّر الخدمات بدها تأكيد.") + '</p>';
    logistics.hidden = false;
    window.dispatchEvent(new CustomEvent("roamly:routemapupdate", { detail: active }));
  }

  function tripDates() {
    const start = new Date(active.date + "T12:00:00Z");
    if (Number.isNaN(start.getTime())) return "";
    const end = new Date(start);
    end.setUTCDate(start.getUTCDate() + active.days - 1);
    return new Intl.DateTimeFormat(ar() ? "ar-JO" : "en-US", {
      day: "numeric", month: "short", year: "numeric", timeZone: "UTC",
    }).formatRange(start, end);
  }

  function saveContext() {
    active.selectedIds = [...selection];
    P.write("roamlyLegacyPlan:" + P.email(), active);
    P.write("roamly-concierge-plan", active);
    if (active.packageBooking) sessionStorage.setItem("roamlyPlannerDraft", JSON.stringify(active));
  }

  function attachServices(values, newBooking = false) {
    if (!summary || !values.destination.trim()) return;
    lastValues = values;
    const saved = P.read("roamlyLegacyPlan:" + P.email(), null);
    const draft = JSON.parse(sessionStorage.getItem("roamlyPlannerDraft") || "null");
    const restoring = sessionStorage.getItem("roamlyPlannerContact") || sessionStorage.getItem("roamlyPlannerExplicitResume");
    const prior = restoring ? draft || saved : newBooking ? active : active || saved || draft;
    const days = Math.max(1, Math.min(10, parseInt(values.duration) || 6));
    const travelers = Math.max(1, Math.min(20, Number(values.travelers) || 1));
    const same = prior && prior.destination === values.destination && prior.date === values.travelDate &&
      prior.days === days && prior.travelers === travelers &&
      JSON.stringify(prior.stops || [{ destination: prior.destination, days: prior.days }]) === JSON.stringify(values.stops) &&
      (window.RoamlyTripStyles.resolve(prior.style) || "Adventure & Nature") === values.style;
    const interests = (values.interests || "").split(/,\s*/).filter(Boolean);
    const accounts = new Map(P.read("roamlyLocalAccounts", []).map((account) => [account.id, account]));
    const preferredStyles = values.styles || [values.style];
    const tripStyles = window.RoamlyTripStyles;
    const matchesStyle = (service, style) => tripStyles.offerMatches(service, style, accounts, values);
    const availableStyles = [...form.elements.style.options].filter((option) => !option.disabled).map((option) => option.value);
    const reviews = P.read("roamly-community-posts", []);
    const candidates = C.services().filter((s) =>
      P.isPlannerSupplierOffer(s, accounts.get(s.supplierId)) &&
      window.RoamlyJourney.matchesOfferTrip(s, values) &&
      (!values.supplierId || s.supplierId === values.supplierId),
    ).map((service) => {
      const keywords = [service.category, service.title, service.description, service.serviceType].join(" ").toLowerCase();
      const ratings = reviews.filter((review) => review.supplierReview?.id === service.supplierId &&
        Number(review.rating) >= 1 && Number(review.rating) <= 5);
      const stars = ratings.length ? ratings.map((review) => Number(review.rating)) :
        (service.ratings || []).map((rating) => Number(rating.value)).filter((rating) => rating >= 1 && rating <= 5);
      const rating = stars.length ? stars.reduce((sum, value) => sum + value, 0) / stars.length : null;
      return {
        service,
        rating,
        cents: Math.round(C.cost(service, travelers) * 100),
        interests: interests.filter((interest) => keywords.includes(interest.toLowerCase())),
      };
    });
    const preferred = candidates.map((entry) => ({ ...entry, style: preferredStyles.find((style) => matchesStyle(entry.service, style)) }))
      .filter((entry) => entry.style);
    const nearby = preferred.length ? [] : candidates.map((entry) => ({ ...entry,
      style: availableStyles.find((style) => tripStyles.supplierMatches(entry.service, style, accounts)) }))
      .filter((entry) => entry.style);
    const catalogFallback = nearby.length > 0;
    offers = catalogFallback ? nearby : preferred;
    offerStyles = new Map(offers.map(({ service, style }) => [service.id, style]));
    active = {
      ...values,
      id: !same ? id() : prior.id,
      destination: values.destination.trim(),
      date: values.travelDate,
      days,
      travelers,
      budgetStyle: values.budget,
      serviceIds: offers.map(({ service }) => service.id),
      manualOfferSelection: true,
      offerBooking: true,
      packageBooking: true,
      offerDates: same ? { ...prior.offerDates } : {},
      catalogFallback,
      catalogStyles: catalogFallback ? [...new Set(offers.map(({ style }) => style))] : preferredStyles,
    };
    const prices = offersById();
    selection = new Set(
      same && prior.manualOfferSelection
        ? (prior.selectedIds || []).filter((serviceId) => prices.has(serviceId))
        : [],
    );
    for (const { service } of offers) {
      const visit = offerWindow(service);
      if (!active.offerDates[service.id] || active.offerDates[service.id] < visit.min || active.offerDates[service.id] > visit.max) {
        active.offerDates[service.id] = visit.min;
      }
    }
    saveContext();
    summary.hidden = !plan.hidden;
    renderOffers();
    renderTripPayment();
  }

  function offerGroup(service) {
    const destination = offerWindow(service).destination;
    const type = window.RoamlyTripStyles.activityType(service) || text("Local experiences", "تجارب محلية");
    const style = offerStyles.get(service.id);
    return { key: JSON.stringify([style, destination, type]), destination, type, style };
  }

  function showOffer({ service: s, cents, rating }) {
    const checked = selection.has(s.id);
    const title = ar() && s.titleAr ? s.titleAr : s.title;
    const visit = offerWindow(s);
    const provider = s.supplierName || text("Local provider", "مزوّد محلي");
    const vendorMeta = [
      rating === null ? text("No reviews yet", "لسه ما في تقييمات") : "★ " + rating.toFixed(1) + " / 5",
      s.duration,
      "",
    ].filter(Boolean).join(" · ");
    const photo = String(s.coverImage || "").trim();
    const hasPhoto = /^(?:https?:\/\/|data:image\/(?:jpeg|png|webp|gif);base64,|(?:\.\.\/|\/)?shared\/assets\/img\/)/i.test(photo);
    const src = hasPhoto ? photo : (window.RoamlySupplierServices.categoryPhotos[s.category] || "/shared/assets/img/hero-featured.png");
    const thumbnail = '<img loading="lazy" decoding="async" alt="" src="' + esc(src) + '">' +
      '<span class="planner-photo-caption"' + (hasPhoto ? ' hidden' : '') + '>' +
      text("Illustrative photo", "صورة توضيحية") + '</span>';
    return '<article class="planner-offer planner-compare-row travel-result' + (checked ? ' is-selected' : '') + '">' +
      '<div class="planner-provider-photo">' + thumbnail + '</div>' +
      '<div class="planner-compare-provider"><h3>' + esc(title) + '</h3><p>' + esc(provider) + '</p><small>' + esc(vendorMeta) + '</small>' +
      '<div class="planner-compare-tools"><button type="button" data-planner-supplier-details="' + esc(s.id) + '">' +
      text("Details", "التفاصيل") + '</button><button type="button" data-planner-supplier-chat="' + esc(s.id) + '">' +
      text("Chat", "محادثة") + '</button></div></div>' +
      '<div class="planner-compare-price"><strong>' + esc(usd(cents)) + '</strong><small>' +
      text("Group total", "إجمالي المجموعة") + '</small><small>' +
      esc(usd(Math.round(Number(s.price) * 100)) + " / " + C.priceUnitLabel(s)) + '</small></div>' +
      '<div class="planner-compare-pick"><label class="planner-offer__select"><input type="checkbox" data-service-select="' +
      esc(s.id) + '"' + (checked ? ' checked' : '') + '>' + text("Select", "اختاري") +
      '<span class="sr-only"> ' + esc(title) + '</span></label>' +
      '<label class="planner-offer__date"' + (checked ? '' : ' hidden') + '>' + text("Date", "التاريخ") +
      '<input class="input" type="date" data-offer-date="' + esc(s.id) + '" value="' + esc(active.offerDates[s.id] || visit.min) +
      '" min="' + esc(visit.min) + '" max="' + esc(visit.max) + '"></label></div></article>';
  }

  function renderOffers() {
    const savedSuppliers = P.read(savedSuppliersKey(), []);
    const chosenStyles = active.catalogStyles || active.styles || [active.style];
    if (styleFilter && !chosenStyles.includes(styleFilter)) styleFilter = "";
    const scopedOffers = styleFilter ? offers.filter(({ style }) => style === styleFilter) : offers;
    const sorted = scopedOffers.filter(({ service, rating }) => (!providerFilter ||
      (providerFilter === "saved" ? savedSuppliers.includes(service.supplierId) : service.supplierId === providerFilter)) &&
      (!minimumRating || rating >= minimumRating)).sort((a, b) =>
      (order === "rating" ? (b.rating ?? -1) - (a.rating ?? -1) : order === "price" ? a.cents - b.cents :
        b.interests.length - a.interests.length || a.cents - b.cents) ||
      compareText(a.service.title, b.service.title) || compareText(a.service.id, b.service.id),
    );
    const groups = new Map();
    for (const { service } of scopedOffers) {
      const group = offerGroup(service);
      if (!groups.has(group.key)) groups.set(group.key, { ...group, providers: new Set(), count: 0 });
      const entry = groups.get(group.key);
      entry.providers.add(service.supplierId);
      entry.count++;
    }
    if (!groups.has(serviceGroup)) serviceGroup = (sorted[0] && offerGroup(sorted[0].service).key) || groups.keys().next().value || "";
    const currentGroup = groups.get(serviceGroup);
    const comparable = sorted.filter(({ service }) => offerGroup(service).key === serviceGroup);
    const providers = new Map(scopedOffers.map(({ service }) => [service.supplierId, service.supplierName]));
    const shown = comparable.filter(({ service }, index) => index < visibleOfferCount || selection.has(service.id));
    summary.innerHTML =
      '<header class="planner-offers__head"><div><h2 id="planner-offers-title">'+text("Book experiences through Roamly", "احجزي التجارب عبر روملي")+
      '</h2><p><bdi>'+esc(active.origin ? active.origin + " → " + routeName() : routeName())+
      '</bdi> · '+esc([tripDates(), active.days + " " + text("days", "أيام"),
        active.travelers + " " + text("travelers", "مسافرين")].filter(Boolean).join(" · "))+'</p></div>'+
      '<a class="btn btn--soft" href="#planner-options">'+text("Edit trip", "عدّل الرحلة")+'</a></header>'+
      '<div class="planner-offers__criteria"><p>'+esc(chosenStyles.map((style) => I.translate(style)).join(" · "))+'</p></div>'+
      (active.catalogFallback ? '<p class="planner-offers__empty">' + text(
        "No exact match for your interests. Here are other published experiences for your stops and group size.",
        "ما في تطابق كامل مع اهتماماتك. هاي تجارب منشورة ثانية بتناسب محطاتك وعدد المسافرين.") + '</p>' : '') +
      (chosenStyles.length > 1 ? '<label class="field planner-compare-style"><span class="field__label">' +
        text("Filter by trip style", "فلترة حسب ستايل الرحلة") + '</span><select class="input" data-offer-style><option value="">' +
        text("All selected styles", "كل الستايلات المختارة") + '</option>' + chosenStyles.map((style) => '<option value="' +
        esc(style) + '">' + esc(I.translate(style)) + '</option>').join("") + '</select></label>' : '') +
      (scopedOffers.length
        ? '<div class="planner-compare-group"><label class="field"><span class="field__label">' +
          text("Service to compare", "الخدمة اللي بدك تقارنيها") + '</span><select class="input" data-offer-group>' +
          [...groups.values()].map((group) => '<option value="' + esc(group.key) + '">' + esc(I.translate(group.type) +
          ' · ' + group.destination + (chosenStyles.length > 1 && !styleFilter ? ' · ' + I.translate(group.style) : '') + ' · ' + (group.providers.size === 1 ? text("1 provider", "مزوّد واحد") :
            group.providers.size + ' ' + text("providers", "مزوّدين"))) + '</option>').join("") +
          '</select></label><p>' + text("Choose a service to compare providers for the same stop. Selections stay saved when you switch services.",
            "اختاري خدمة عشان تقارني المزوّدين بنفس المحطّة. اختياراتك بتضل محفوظة لما تغيّري الخدمة.") + '</p></div>' +
          '<div class="planner-offers__sort planner-compare-filters"><label>'+
          text("Sort by", "رتّب حسب")+' <select class="input" data-offer-order><option value="match">'+text("Best match", "أفضل تطابق")+
          '</option><option value="price">'+text("Lowest group price", "أقل سعر للمجموعة")+'</option><option value="rating">'+
          text("Highest rating", "أعلى تقييم")+'</option></select></label><label>'+text("Minimum rating", "أقل تقييم")+
          ' <select class="input" data-offer-rating><option value="0">'+text("Any rating", "أي تقييم")+'</option><option value="4">4+</option><option value="4.5">4.5+</option></select></label>'+
          '<label>'+text("Provider", "المزوّد")+' <select class="input" data-offer-provider><option value="">'+text("All providers", "كل المزوّدين")+
          '</option><option value="saved">'+text("Saved providers", "المزوّدون المحفوظون")+'</option>'+
          [...providers].map(([key, name]) => '<option value="'+esc(key)+'">'+esc(name)+'</option>').join("")+'</select></label></div>'+
          (!comparable.length ? '<p class="planner-offers__empty">'+text("No offers in this service match your filters. Change the filters or choose another service.", "ما في عروض بهالخدمة بتطابق الفلاتر. غيّري الفلاتر أو اختاري خدمة ثانية.")+'</p>' : '')+
          (comparable.length ? '<h3 class="planner-compare-title">' + esc(I.translate(currentGroup.type) + ' · ' + currentGroup.destination) +
            '</h3><p class="stay-note">' + (comparable.length === 1 ? text("1 matching offer", "عرض واحد مطابق") :
              comparable.length + ' ' + text("matching offers", "عروض مطابقة")) + '</p>' : '') +
          '<div class="planner-offers__list">'+shown.map((offer) => showOffer(offer)).join("")+'</div>'+
          (shown.length < comparable.length ? '<button class="btn btn--soft planner-show-offers" type="button" data-show-more-offers>'+
            text("Show more offers", "اعرض عروض أكثر")+' · '+(comparable.length - shown.length)+'</button>' : "")
        : '<p class="planner-offers__empty">'+text(
          "No published Roamly offers match your stops and group size. You can change your route or continue to your itinerary.",
          "ما في عروض منشورة بروملي بتناسب محطاتك وعدد المسافرين. بتقدري تعدّلي المسار أو تكمّلي لمراجعة خطتك.",
        )+'</p>')+
      '<div class="planner-offers__review"><div class="planner-offers__total"><p role="status" data-offer-total></p>'+
      '<div class="planner-offers__actions"><button class="btn btn--soft" type="button" data-edit-interests>' +
      text("Back to trip interests", "ارجعي لاهتمامات الرحلة") + '</button><button class="btn btn--primary" type="button" data-build-trip>'+
      text("Build my itinerary", "ابنِ برنامج رحلتي")+'</button></div></div>'+
      '<div data-offer-selection-list></div>'+
      '<p class="planner-offers__feedback" role="status" data-offer-feedback></p></div>';
    for (const img of summary.querySelectorAll(".planner-provider-photo img")) {
      img.addEventListener("error", () => {
        img.nextElementSibling.hidden = false;
        img.src = "/shared/assets/img/hero-featured.png";
      }, { once: true });
    }
    const sort = summary.querySelector("[data-offer-order]");
    if (sort) sort.value = order;
    if (sort) summary.querySelector("[data-offer-rating]").value = minimumRating;
    if (sort) summary.querySelector("[data-offer-provider]").value = providerFilter;
    if (sort) summary.querySelector("[data-offer-group]").value = serviceGroup;
    const styles = summary.querySelector("[data-offer-style]");
    if (styles) styles.value = styleFilter;
    updateSelection();
    const bookings = P.read("roamly-market-requests", []).filter((booking) =>
      !booking.tripOnly && booking.status !== "Inquiry" && booking.tripContext?.itinerary?.id === active.id && booking.travelerEmail === P.email(),
    );
    if (bookings.length) {
      const updates = document.createElement("div");
      updates.className = "rx-notice";
      const title = document.createElement("strong");
      title.textContent = text("Booking updates", "تحديثات الحجز");
      updates.append(title);
      for (const booking of bookings) {
        const row = document.createElement("p");
        row.textContent = booking.serviceTitle + " · " + I.translate(booking.status);
        updates.append(row);
      }
      const track = document.createElement("a");
      track.className = "rx-link";
      track.href = "/inbox";
      track.textContent = text("Track requests", "تابع طلباتك");
      updates.append(track);
      for (const group of new Set(bookings.filter((booking) => booking.payment && !booking.tripContext?.itinerary?.offerBooking)
        .map((booking) => booking.bookingGroupId).filter(Boolean))) {
        const link = document.createElement("a");
        link.className = "rx-link";
        link.href = "/pricing?group=" + encodeURIComponent(group);
        link.textContent = text("View receipt", "عرض الإيصال");
        updates.append(link);
      }
      summary.querySelector(".planner-offers__review").before(updates);
    }
    I.apply();
  }

  function updateSelection() {
    const total = summary.querySelector("[data-offer-total]");
    total.textContent = selection.size
      ? selection.size + " " + text("selected", "محددة") + " · " + usd(selectedTotal())
      : text("No supplier offers selected", "ما اخترت عروض مزوّدين");
    summary.querySelector("[data-build-trip]").textContent = selection.size
      ? text("Review my itinerary", "راجعي برنامج الرحلة")
      : text("Continue without supplier offers", "تابعي بدون عروض مزوّدين");
    const review = summary.querySelector("[data-offer-selection-list]");
    review.innerHTML = offers.filter(({ service }) => selection.has(service.id)).map(({ service, cents }) =>
      '<div class="planner-compare-selected"><span>' + esc((ar() && service.titleAr ? service.titleAr : service.title) +
      ' · ' + (service.supplierName || offerGroup(service).destination) + ' · ' + usd(cents)) +
      '</span><button type="button" class="btn btn--soft" data-remove-offer="' + esc(service.id) + '">' +
      text("Remove", "إزالة") + '</button></div>').join("");
  }

  window.addEventListener("roamly:planrendered", (e) => attachServices(e.detail));
  window.addEventListener("roamly:plannerdaysrefreshed", () => {
    if (active) renderTripPayment();
  });
  window.addEventListener("roamly:offersrequested", (event) => {
    visibleOfferCount = 3;
    order = { Budget: "price", Luxury: "rating" }[event.detail.budget] || "match";
    providerFilter = "";
    minimumRating = 0;
    serviceGroup = "";
    styleFilter = "";
    attachServices(event.detail, true);
    sessionStorage.removeItem("roamlyPlannerExplicitResume");
    if (!summary.hidden) summary.focus();
    const contact = sessionStorage.getItem("roamlyPlannerContact");
    if (contact && P.account()) {
      sessionStorage.removeItem("roamlyPlannerContact");
      const match = offers.find(({ service }) => service.id === contact);
      if (match && offerGroup(match.service).key !== serviceGroup) {
        serviceGroup = offerGroup(match.service).key;
        renderOffers();
      }
      summary.querySelector('[data-planner-supplier-details="' + CSS.escape(contact) + '"]')?.click();
    }
  });
  if (form && summary) {
    const printSections = ".day-card, .planner-result-disclosure";
    let closedForPrint = [];
    window.addEventListener("beforeprint", () => {
      closedForPrint = [...plan.querySelectorAll(printSections)].filter((section) => !section.open);
      closedForPrint.forEach((section) => { section.open = true; });
    });
    window.addEventListener("afterprint", () => {
      closedForPrint.forEach((section) => { section.open = false; });
      closedForPrint = [];
    });
    function reviewOffers() {
      if (!active) return;
      plan.hidden = true;
      attachServices(lastValues);
      summary.hidden = false;
      window.dispatchEvent(new Event("roamly:editoffers"));
      summary.focus();
    }
    window.addEventListener("roamly:reviewoffers", reviewOffers);
    plan.addEventListener("click", (event) => {
      if (!event.target.closest("[data-review-offers]")) return;
      event.preventDefault();
      reviewOffers();
    });
    summary.addEventListener("click", (event) => {
      if (!event.target.closest("[data-edit-interests]")) return;
      window.dispatchEvent(new Event("roamly:editinterests"));
    });
    function renderSupplierActions(actions, dialog, offer) {
      const serviceId = offer.service.id;
      const status = document.createElement("p");
      status.className = "supplier-action-status";
      status.dataset.plannerDialogAction = "";
      status.setAttribute("role", "status");
      const choose = document.createElement("button");
      choose.type = "button";
      choose.className = "btn-gold";
      choose.dataset.plannerDialogAction = "";
      choose.textContent = selection.has(serviceId)
        ? text("Back to selected offers", "ارجع للعروض المختارة")
        : text("Add offer to trip", "ضيف العرض للرحلة");
      choose.addEventListener("click", () => {
        const choice = summary.querySelector('[data-service-select="' + CSS.escape(serviceId) + '"]');
        if (choice && !choice.checked) choice.click();
        if (!selection.has(serviceId)) {
          status.textContent = text("This offer is no longer available to select.", "هالعرض حاليًا ما عاد متاح للاختيار.");
          return;
        }
        dialog.close();
      });
      actions.append(choose, status);
    }

    function renderSupplierConversation(content, dialog, service) {
      const section = document.createElement("section");
      section.className = "planner-supplier-conversation";
      const heading = document.createElement("h3");
      heading.textContent = text("Contact supplier", "تواصل مع المزوّد");
      section.append(heading);
      content.prepend(section);

      const traveler = P.account();
      if (!traveler || traveler.role !== "traveler") {
        const link = document.createElement("a");
        link.className = "btn btn--soft";
        link.href = "/sign-in?next=trip-plan";
        link.textContent = text("Sign in to contact the supplier", "سجّل دخولك لتتواصل مع المزوّد");
        link.addEventListener("click", () => {
          sessionStorage.setItem("roamlyPendingPlanner", JSON.stringify(lastValues));
          sessionStorage.setItem("roamlyPlannerContact", service.id);
        });
        section.append(link);
        return;
      }

      const thread = document.createElement("div");
      thread.className = "planner-supplier-thread";
      thread.setAttribute("role", "log");
      const form = document.createElement("form");
      const label = document.createElement("label");
      label.textContent = text("Your question", "سؤالك");
      const message = document.createElement("textarea");
      message.className = "input";
      message.required = true;
      message.maxLength = 600;
      message.rows = 2;
      const submit = document.createElement("button");
      submit.type = "submit";
      submit.className = "btn btn--primary";
      submit.textContent = text("Send question", "ابعث السؤال");
      label.append(message);
      const status = document.createElement("p");
      status.setAttribute("role", "status");
      form.append(label, submit, status);
      const tools = document.createElement("div");
      tools.className = "planner-chat-actions";
      const openChats = document.createElement("a");
      openChats.className = "btn btn--soft";
      openChats.textContent = text("Open My Chats", "افتح محادثاتي");
      const saveProvider = document.createElement("button");
      saveProvider.type = "button";
      saveProvider.className = "btn btn--soft";
      function showSaved() {
        const saved = P.read(savedSuppliersKey(), []).includes(service.supplierId);
        saveProvider.setAttribute("aria-pressed", String(saved));
        saveProvider.textContent = saved ? text("Saved provider", "مزوّد محفوظ") : text("Save provider", "احفظ المزوّد");
      }
      saveProvider.addEventListener("click", () => {
        const saved = new Set(P.read(savedSuppliersKey(), []));
        if (saved.has(service.supplierId)) saved.delete(service.supplierId);
        else saved.add(service.supplierId);
        try {
          P.write(savedSuppliersKey(), [...saved]);
          showSaved();
        } catch {
          status.textContent = text("Could not save the provider.", "تعذّر حفظ المزوّد.");
        }
      });
      showSaved();
      tools.append(saveProvider, openChats);
      section.append(thread, form, tools);

      const owns = (request) => request.travelerEmail === P.email() &&
        request.serviceId === service.id && request.supplierId === service.supplierId &&
        request.tripContext?.itinerary?.id === active.id;
      function renderThread() {
        thread.replaceChildren();
        const matching = P.read("roamly-market-requests", []).filter(owns);
        const latest = matching.at(-1);
        openChats.href = "/inbox";
        for (const request of matching) {
          for (const entry of request.messages || []) {
            const row = document.createElement("p");
            row.textContent = (entry.from ? entry.from + " · " : "") + entry.text;
            thread.append(row);
          }
        }
      }

      form.addEventListener("submit", (event) => {
        event.preventDefault();
        const body = message.value.trim();
        if (!body || P.email() !== traveler.email.toLowerCase()) return;
        if (!C.services().some((offer) => offer.id === service.id && offer.supplierId === service.supplierId)) {
          status.textContent = text("This offer is no longer available.", "هالعرض ما عاد متاح.");
          return;
        }
        const requests = P.read("roamly-market-requests", []);
        let request = requests.findLast((item) => owns(item) && ["Inquiry", "Pending", "Confirmed"].includes(item.status));
        const now = new Date().toISOString();
        if (!request) {
          request = {
            id: "inquiry-" + id(), serviceId: service.id, supplierId: service.supplierId,
            supplierName: service.supplierName, serviceTitle: service.title, serviceType: service.serviceType,
            category: service.category, travelerEmail: P.email(), travelerName: traveler.name,
            travelers: active.travelers, date: active.offerDates[service.id] || defaultOfferDate(service),
            destinationCountry: offerWindow(service).destination, status: "Inquiry", message: body, messages: [], createdAt: now,
            tripContext: { destination: offerWindow(service).destination, itinerary: { id: active.id } },
          };
          requests.push(request);
        }
        request.messages = [...(request.messages || []), { from: traveler.name, text: body, at: now }];
        try {
          P.write("roamly-market-requests", requests);
          message.value = "";
          status.textContent = text("Question saved in this conversation.", "انحفظ سؤالك بهالمحادثة.");
          renderThread();
        } catch {
          status.textContent = text("Could not save the question. Try again.", "تعذّر حفظ السؤال. جرّب مرة ثانية.");
        }
      });

      function updateThread(event) {
        if (event.key === "roamly-market-requests") renderThread();
      }
      window.addEventListener("storage", updateThread);
      dialog.addEventListener("close", () => window.removeEventListener("storage", updateThread), { once: true });
      renderThread();
    }

    function openSupplierDetails(event) {
      const trigger = event.target.closest("[data-planner-supplier-details], [data-planner-supplier-chat]");
      if (!trigger) return;
      const offer = offers.find(({ service }) => service.id === (trigger.dataset.plannerSupplierDetails || trigger.dataset.plannerSupplierChat));
      if (!offer) return;
      const email = P.email();
      const booking = email && P.read("roamly-market-requests", []).filter((item) =>
        item.travelerEmail === email && item.serviceId === offer.service.id &&
        item.tripContext?.itinerary?.id === active.id,
      ).at(-1);
      window.RoamlySupplierDetails.open(offer.service, {
        groupTotal: offer.cents,
        bookingStatus: booking?.status === "Inquiry" ? "" : booking?.status,
        decorate: (content, dialog) => {
          renderSupplierConversation(content, dialog, offer.service);
          if (trigger.hasAttribute("data-planner-supplier-chat")) {
            requestAnimationFrame(() => content.querySelector(".planner-supplier-conversation textarea, .planner-supplier-conversation a")?.focus());
          }
        },
        renderActions: plan.contains(trigger) ? undefined : (actions, dialog) => renderSupplierActions(actions, dialog, offer),
      });

    }
    summary.addEventListener("click", openSupplierDetails);
    summary.addEventListener("click", (event) => {
      const remove = event.target.closest("[data-remove-offer]");
      if (!remove || !active) return;
      selection.delete(remove.dataset.removeOffer);
      const card = summary.querySelector('[data-service-select="' + CSS.escape(remove.dataset.removeOffer) + '"]');
      if (card) {
        card.checked = false;
        const row = card.closest(".planner-offer");
        row.classList.remove("is-selected");
        row.querySelector(".planner-offer__date").hidden = true;
      }
      plan.hidden = true;
      saveContext();
      updateSelection();
      (card || summary.querySelector("[data-build-trip]")).focus({ preventScroll: true });
    });
    summary.addEventListener("click", (event) => {
      if (!event.target.closest("[data-show-more-offers]")) return;
      const known = new Set([...summary.querySelectorAll("[data-service-select]")].map((input) => input.dataset.serviceSelect));
      visibleOfferCount += 3;
      renderOffers();
      [...summary.querySelectorAll("[data-planner-supplier-details]")].find((button) =>
        !known.has(button.dataset.plannerSupplierDetails),
      )?.focus();
    });
    plan.addEventListener("click", openSupplierDetails);
    summary.addEventListener("change", (e) => {
      const input = e.target;
      if (!active) return;
      if (input.matches("[data-offer-order], [data-offer-rating], [data-offer-provider], [data-offer-group], [data-offer-style]")) {
        if (input.matches("[data-offer-order]")) order = input.value;
        if (input.matches("[data-offer-rating]")) minimumRating = Number(input.value);
        if (input.matches("[data-offer-provider]")) providerFilter = input.value;
        if (input.matches("[data-offer-group]")) serviceGroup = input.value;
        if (input.matches("[data-offer-style]")) {
          styleFilter = input.value;
          providerFilter = "";
          serviceGroup = "";
        }
        const selector = Array.from(input.attributes).find((attr) => attr.name.startsWith("data-offer-")).name;
        visibleOfferCount = 3;
        renderOffers();
        summary.querySelector("[" + selector + "]").focus();
        return;
      }
      if (input.matches("[data-offer-date]")) {
        if (!input.value || !input.reportValidity()) {
          input.value = active.offerDates[input.dataset.offerDate] || input.min;
          return;
        }
        active.offerDates[input.dataset.offerDate] = input.value;
        if (plan) plan.hidden = true;
        saveContext();
        return;
      }
      if (!input.matches("[data-service-select]")) return;
      const key = input.dataset.serviceSelect;
      const feedback = summary.querySelector("[data-offer-feedback]");
      feedback.textContent = "";
      if (input.checked) selection.add(key);
      else selection.delete(key);
      const card = input.closest(".planner-offer");
      card.classList.toggle("is-selected", input.checked);
      card.querySelector(".planner-offer__date").hidden = !input.checked;
      if (plan) plan.hidden = true;
      saveContext();
      updateSelection();
    });
    plan.addEventListener("click", (event) => {
      if (!event.target.closest("[data-trip-payment]") || !active || plan.hidden) return;
      const payment = existingTripPayment();
      if (payment) {
        const bookings = P.read("roamly-market-requests", []).filter((booking) =>
          booking.bookingGroupId === payment.bookingGroupId && booking.travelerEmail === P.email());
        C.openCheckout([], payment.tripContext?.itinerary || active, bookings);
        return;
      }
      if (!selection.size) return;
      C.openCheckout([...selection], { ...active, packageBooking: true, essentials: [], externalEstimates: essentialsForTrip() });
    });
    const feedback = (message) => {
      const el = plan.querySelector("[data-planner-tool-feedback]");
      if (el) el.textContent = message;
    };
    const download = (content, type, name) => {
      const url = URL.createObjectURL(new Blob([content], { type })),
        a = document.createElement("a");
      a.href = url;
      a.download = name;
      a.click();
      setTimeout(() => URL.revokeObjectURL(url), 1000);
    };
    document.querySelector(".tool-btn--sync")?.addEventListener("click", () => {
      if (!active) return;
      const clean = (s) =>
        String(s)
          .replace(/\\/g, "\\\\")
          .replace(/\r\n|\r|\n/g, "\\n")
          .replace(/,/g, "\\,")
          .replace(/;/g, "\\;");
      let lines = [
        "BEGIN:VCALENDAR",
        "VERSION:2.0",
        "PRODID:-//Roamly//Travel Plan//EN",
        "CALSCALE:GREGORIAN",
      ];
      dayList.querySelectorAll(".day-card").forEach((day, index) => {
        const scheduled = day.querySelector(".day-card__date")?.dateTime;
        const date = scheduled
          ? new Date(scheduled + "T12:00:00Z")
          : new Date(active.date + "T12:00:00Z");
        if (!scheduled) date.setUTCDate(date.getUTCDate() + index);
        const next = new Date(date);
        next.setUTCDate(next.getUTCDate() + 1);
        const iso = (d) => d.toISOString().slice(0, 10).replaceAll("-", "");
        lines.push(
          "BEGIN:VEVENT",
          "UID:" + active.id + "-" + index + "@roamly.local",
          "DTSTAMP:" +
            new Date()
              .toISOString()
              .replace(/[-:]/g, "")
              .replace(/\.\d{3}/, ""),
          "DTSTART;VALUE=DATE:" + iso(date),
          "DTEND;VALUE=DATE:" + iso(next),
          "SUMMARY:" +
            clean(day.querySelector(".day-card__title").textContent),
          "DESCRIPTION:" +
            clean(
              [...day.querySelectorAll(".timeline__title > span, [data-day-experience-name]")]
                .map((el) => el.textContent)
                .concat(index === 0 ? [text("Home to airport, outbound flight and arrival transfer", "من البيت للمطار، رحلة الذهاب وتوصيل الوصول")] : [])
                .concat(index === dayList.childElementCount - 1 ? [text("Airport transfer, return flight and ride home", "توصيل للمطار، رحلة العودة والرجعة للبيت")] : [])
                .join("\n"),
            ),
          "END:VEVENT",
        );
      });
      lines.push("END:VCALENDAR");
      download(lines.join("\r\n") + "\r\n", "text/calendar;charset=utf-8", "roamly-itinerary.ics");
      feedback(
        text(
          "Calendar file downloaded. Import it into Google, Apple or Outlook Calendar.",
          "تم تنزيل ملف التقويم. استورده إلى تقويم جوجل أو آبل أو أوتلوك.",
        ),
      );
    });
    document.querySelector(".tool-btn--pdf")?.addEventListener("click", () => {
      feedback(
        text("Choose “Save as PDF” in the print dialog.", "اختر «حفظ بصيغة PDF» في نافذة الطباعة."),
      );
      window.print();
    });
    const restored = P.read("roamlyLegacyPlan:" + P.email(), null);
    if (restored && P.account() && new URLSearchParams(location.search).get("viewPlan") === "1") {
      Object.entries(restored).forEach(([key, value]) => {
        const field = form.elements.namedItem(key);
        if (field && "value" in field && typeof value === "string") field.value = value;
      });
      sessionStorage.setItem(
        "roamlyAdventurePlannerContext",
        JSON.stringify({ ...restored, travelDate: restored.date, duration: restored.days + " days" }),
      );
      location.replace("/jordan/plan?resumePlan=1");
    }
  }
  const audienceNav = document.querySelector("[data-pricing-audiences]");
  if (audienceNav) {
    for (const amount of document.querySelectorAll("[data-supplier-price]")) {
      const plan = P.plans[amount.dataset.supplierPrice];
      amount.textContent = new Intl.NumberFormat(ar() ? "ar-JO" : "en-US", {
        style: "currency", currency: plan.currency,
      }).format(plan.amount / 100);
    }
    const links = [...audienceNav.querySelectorAll("a")];
    const showAudience = () => {
      const active = links.find((link) => link.hash === location.hash) || links[0];
      for (const link of links) {
        document.querySelector(link.hash).hidden = link !== active;
        if (link === active) link.setAttribute("aria-current", "true");
        else link.removeAttribute("aria-current");
      }
    };
    audienceNav.addEventListener("click", (event) => {
      const link = event.target.closest("a");
      if (!link || event.ctrlKey || event.metaKey || event.shiftKey || event.altKey) return;
      event.preventDefault();
      if (location.hash !== link.hash) history.pushState(null, "", link.hash);
      showAudience();
    });
    const showTabs = () => { if (links.some((link) => link.hash === location.hash)) audienceNav.scrollIntoView({ behavior: "instant" }); };
    window.addEventListener("hashchange", () => { showAudience(); showTabs(); });
    showAudience();
    window.addEventListener("load", () => requestAnimationFrame(showTabs));
  }
  document.querySelectorAll(".plan-card__cta[data-plan]").forEach((button) => {
    const key = button.dataset.plan;
    button.addEventListener("click", (e) => {
      e.preventDefault();
      sessionStorage.setItem("roamlySelectedSubscription", key);
      location.href = "/pricing?plan=" + encodeURIComponent(key);
    });
  });
  document.addEventListener("roamly:languagechange", () => {
    if (lastValues && summary && (!summary.hidden || !plan.hidden)) attachServices(lastValues);
  });
  window.addEventListener("storage", (e) => {
    if (e.key === "roamly-market-requests" || e.key === "roamly-market-services") {
      if (lastValues && summary && (!summary.hidden || !plan.hidden)) attachServices(lastValues);
    }
  });
  window.addEventListener("roamly:bookingschange", () => {
    if (lastValues && summary && (!summary.hidden || !plan.hidden)) attachServices(lastValues);
  });
  I.apply();
})();
