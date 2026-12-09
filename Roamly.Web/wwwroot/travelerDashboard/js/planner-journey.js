(function () {
  "use strict";

  const form = document.querySelector("[data-planner-form]");
  if (!form) return;

  const personal = form.hasAttribute("data-jordan-traveler");
  const progress = document.querySelector("[data-planner-progress]");
  const route = form.querySelector("[data-route-stops]");
  const stylePanel = form.querySelector('[data-planner-step-panel="providers"]');
  const routePanel = form.querySelector('[data-planner-step-panel="trip"]');
  const stages = personal ? [["Trip details","تفاصيل الرحلة"],["Interests","الاهتمامات"],["Your options","خياراتك"],["Your plan","خطّتك"]] : [
    ["Route and flights", "المسار والطيران"], ["Stays", "الإقامة"],
    ["Getting around", "التنقّل"], ["Trip interests", "اهتمامات الرحلة"],
    ["Supplier offers", "عروض المورّدين"], ["Review and book", "المراجعة والحجز"],
  ];
  const nextLabels = personal ? [["Choose interests","اختار اهتماماتك"]] : [["Choose stays", "اختاري الإقامة"], ["Plan transport", "رتّبي التنقّل"], ["Choose experiences", "اختاري اهتماماتك"]];
  const labels = [];
  const ar = () => document.documentElement.lang === "ar";
  const tr = (en, arabic) => ar() ? arabic : en;
  const label = (en, arabic) => {
    const index = labels.push([en, arabic]) - 1;
    return '<span data-journey-label="' + index + '">' + en + '</span>';
  };
  const localize = () => document.querySelectorAll("[data-journey-label]").forEach((element) => {
    element.textContent = tr(...labels[Number(element.dataset.journeyLabel)]);
  });
  const option = ([en, arabic]) => '<option data-journey-label="' +
    (labels.push([en, arabic]) - 1) + '" value="' + en + '">' + en + '</option>';
  const field = (name, en, arabic, control) => '<label class="field"><span class="field__label">' +
    label(en, arabic) + '</span>' + control.replace("{name}", name) + '</label>';
  const select = (name, en, arabic, options) => field(name, en, arabic,
    '<select class="input" name="{name}">' + options.map(option).join("") + '</select>');
  const input = (name, en, arabic, attributes = 'maxlength="160"') =>
    field(name, en, arabic, '<input class="input" name="{name}" ' + attributes + '>');
  const notes = (name, en, arabic) => field(name, en, arabic,
    '<textarea class="input" name="{name}" rows="2" maxlength="500"></textarea>');
  const next = '<button class="btn btn--primary" type="button" data-journey-next>' +
    label("Continue", "متابعة") + '</button>';
  const back = '<button class="btn btn--soft" type="button" data-journey-back>' +
    label("Back", "رجوع") + '</button>';
  const actions = (buttons) => '<div class="planner-wizard-actions planner-wizard-actions--split">' + buttons + '</div>';
  function panel(key, icon, title, description, fields) {
    stylePanel.insertAdjacentHTML("beforebegin", '<section class="planner-step-panel" data-planner-step-panel="' +
      key + '" aria-labelledby="journey-' + key + '-title" hidden><div class="planner-step-heading">' +
      '<span class="planner-step-heading__icon"><i class="fa-solid fa-' + icon + '" aria-hidden="true"></i></span>' +
      '<div><h3 id="journey-' + key + '-title">' + label(...title) + '</h3><p>' + label(...description) +
      '</p></div></div>' + fields + actions(back + next) + '</section>');
  }

  route.innerHTML = '<div class="planner-stop-head"><div><h4>' + (personal ? label("More places in Jordan", "أماكن إضافية بالأردن") : label("More stops in the same country", "محطّات إضافية بنفس البلد")) +
    '</h4><p>' + (personal ? label("Add another place and choose how long to spend there.", "أضف مكان ثاني وحدد قديش بدك تقضي فيه.") : label("Choose a city or place in your destination country and give it part of your trip.", "اختاري مدينة أو مكان ببلد الوجهة وخصّصيله كم يوم من الرحلة.")) +
    '</p></div><button class="btn btn--soft" type="button" data-add-stop>' + label("Add a stop", "أضف محطّة") +
    '</button></div><div data-stop-list></div><p role="status" data-route-note></p>';
  route.insertAdjacentHTML("afterend", actions(next));

  panel("stay", "bed", ["Stay and hotel", "الإقامة والفندق"],
    ["Pick a stop to browse stays on Booking.com or find hotels on the map.", "اختاري المحطة وتصفّحي الإقامات على Booking.com أو شوفي الفنادق على الخريطة."],
    ["stayBudget", "stayStars", "stayDistance", "stayRooms", "stayAmenity"]
      .map((name) => '<input type="hidden" name="' + name + '">').join("") + '<div data-stay-results></div>');
  panel("transport", "car-side", ["Airport rides and local transport", "المطار والتنقّل"],
    ["Book transport on Booking.com whenever you’re ready, or continue to trip interests.", "احجزي مواصلاتك على Booking.com وقت ما يناسبك، أو كمّلي لاختيار اهتمامات الرحلة."],
    '<div class="planner-transport-partners"><article class="planner-transport-partner">' +
    '<i class="fa-solid fa-taxi" aria-hidden="true"></i><h4>' + label("Airport taxis", "تاكسي المطار") +
    '</h4><p>' + label("Arrange a ride between the airport and your stay.", "رتّبي توصيلتك بين المطار ومكان الإقامة.") +
    '</p><a class="btn btn--soft" data-booking-airport-taxis href="https://www.booking.com/taxi/index.html" target="_blank" rel="noopener noreferrer">' +
    label("Book airport taxi on Booking.com", "احجزي تاكسي المطار على Booking.com") +
    '</a></article><article class="planner-transport-partner"><i class="fa-solid fa-car-side" aria-hidden="true"></i><h4>' +
    label("Car rental", "تأجير سيارة") + '</h4><p>' + label("Compare rental cars for your destination.", "قارني السيارات المتاحة بوجهتك.") +
    '</p><a class="btn btn--soft" data-booking-rental href="https://www.booking.com/cars/index.html" target="_blank" rel="noopener noreferrer">' +
    label("Find rental cars on Booking.com", "ابحثي عن سيارة على Booking.com") +
    '</a></article></div>' + ["airportTransfer", "homeTransfer", "airportBudget", "transportMode", "betweenStops", "transportBudget"]
      .map((name) => '<input type="hidden" name="' + name + '">').join(""));

  const transportPanel = form.querySelector('[data-planner-step-panel="transport"]');
  const stayPanel = form.querySelector('[data-planner-step-panel="stay"]');
  routePanel.after(stayPanel, transportPanel, stylePanel);
  stylePanel.querySelector(".planner-wizard-actions").insertAdjacentHTML("afterbegin", back);
  const routeFields = routePanel.querySelector(".planner-fields");
  const dateField = form.elements.travelDate.closest("label");
  routeFields.insertBefore(dateField, form.elements.travelers.closest("label"));
  form.elements.budget.closest("label").hidden = true;
  const duration = form.elements.duration;
  duration.closest("label").hidden = true;
  routeFields.insertAdjacentHTML("afterend", '<div data-flight-fields hidden><div hidden>' +
    select("departureAirport", "Departure airport", "مطار المغادرة", [["", ""]]) +
    select("arrivalAirport", "Arrival airport", "مطار الوصول", [["", ""]]) +
    select("returnAirport", "Return departure airport", "مطار مغادرة العودة", [["", ""]]) +
    '</div><div class="planner-fields planner-flight-party">' +
    input("flightChildren", "Children (0–17)", "الأطفال (٠–١٧)", 'type="number" min="0" max="19" value="0" required') +
    input("flightInfants", "Lap infants (under 2)", "رضّع على الحضن (أقل من سنتين)", 'type="number" min="0" max="19" value="0" required') +
    select("flightCabin", "Cabin class", "درجة الطيران", [["Economy", "اقتصادية"], ["Premium economy", "اقتصادية مميزة"], ["Business", "أعمال"], ["First", "أولى"]]) +
    '</div><div class="planner-fields" data-flight-child-ages></div>' +
    '<input type="hidden" name="flightBaggage"><input type="hidden" name="flightBudget">' +
    '<div class="planner-partner-handoff" data-flight-search></div></div>');
  routeFields.classList.add("planner-route-search");
  const flightPanel = routePanel.querySelector("[data-flight-fields]");
  const flightParty = flightPanel.querySelector(".planner-flight-party");
  const flightSearch = flightPanel.querySelector("[data-flight-search]");
  const datePair = document.createElement("div");
  datePair.className = "planner-route-dates";
  dateField.before(datePair);
  datePair.append(dateField);
  dateField.querySelector(".field__label").innerHTML = (personal ? label("Start date", "تاريخ البداية") : label("Departure", "المغادرة"));
  datePair.insertAdjacentHTML("beforeend", input("flightReturnDate", personal ? "End date" : "Return", personal ? "تاريخ النهاية" : "العودة", 'type="date" required'));
  const travelersPanel = document.createElement("details");
  travelersPanel.className = "planner-travelers-control";
  travelersPanel.innerHTML = '<summary><span class="field__label">' + (personal ? label("Travelers", "المسافرون") : label("Travelers and cabin", "المسافرون والدرجة")) +
    '</span><strong data-flight-party-summary></strong><i class="fa-solid fa-chevron-down" aria-hidden="true"></i></summary>';
  const adultsField = form.elements.travelers.closest("label");
  datePair.after(travelersPanel);
  const travelersPopover = document.createElement("div");
  travelersPopover.className = "planner-travelers-popover";
  travelersPopover.innerHTML = '<h4>' + label("Travelers", "المسافرون") + '</h4>';
  travelersPanel.append(travelersPopover);
  travelersPopover.append(flightParty);
  form.elements.flightChildren.closest("label").after(flightPanel.querySelector("[data-flight-child-ages]"));
  flightParty.prepend(adultsField);
  const cabinField = form.elements.flightCabin.closest("label");
  cabinField.hidden = true;
  travelersPopover.append(cabinField);
  const cabinChoices = document.createElement("fieldset");
  cabinChoices.className = "planner-cabin-choices";
  cabinChoices.innerHTML = '<legend>' + label("Cabin class", "درجة الطيران") + '</legend>';
  for (const option of form.elements.flightCabin.options) {
    const button = document.createElement("button");
    button.type = "button";
    button.className = "btn btn--soft";
    button.dataset.flightCabinChoice = option.value;
    button.innerHTML = '<span data-journey-label="' + option.dataset.journeyLabel + '"></span>';
    cabinChoices.append(button);
  }
  travelersPopover.append(cabinChoices);
  const partyInputs = flightParty.querySelectorAll("input");
  for (const control of partyInputs) {
    control.insertAdjacentHTML("beforebegin", '<span class="planner-party-counter">' +
      '<button type="button" data-party-change="-1">−</button><button type="button" data-party-change="1">+</button></span>');
    const counter = control.previousElementSibling;
    counter.insertBefore(control, counter.lastElementChild);
  }
  travelersPanel.after(flightSearch);
  if (personal) {
    datePair.after(adultsField);
    travelersPanel.classList.add("planner-legacy-control");
    flightSearch.classList.add("planner-legacy-control");
    cabinChoices.classList.add("planner-legacy-control");
    form.elements.origin.closest("label").classList.add("planner-legacy-control");
    form.elements.origin.required = false;
    stayPanel.classList.add("planner-legacy-control");
    transportPanel.classList.add("planner-legacy-control");
  }
  for (const section of [stylePanel, transportPanel, stayPanel]) {
    section.querySelector(".planner-step-heading").insertAdjacentHTML("afterend",
      '<div class="planner-stage-route" data-stage-route hidden><bdi></bdi><small></small></div>');
  }
  const styleChoices = form.querySelector("[data-trip-style-choices]");
  const styleField = form.elements.style;
  const styleOptions = [...styleField.options];
  const availableStyles = new Set(styleOptions.filter((option) => !option.disabled).map((option) => option.value));
  const comingSoon = label("Coming soon", "قريبًا");
  const styleDescriptions = {
    "Adventure & Nature": ["Hiking, water sports and outdoor trips", "مشي، رياضات مائية وطلعات بالطبيعة"],
    "Culinary & Food": ["Food tours, tastings and cooking classes", "جولات أكل، تذوّق ودروس طبخ"],
    "Culture & History": ["Old towns, museums and heritage tours", "مدن قديمة، متاحف وجولات تراثية"],
    "Family Friendly": ["Activities for children and the whole family", "أنشطة للأطفال ولكل العيلة"],
  };
  const activeTiles = [...availableStyles].map((name) => {
    const safe = name.replaceAll("&", "&amp;");
    return '<label class="planner-style-tile"><input type="checkbox" name="journeyStyles" value="' + safe +
      '"><span><strong>' + safe + '</strong><small>' + label(...styleDescriptions[name]) + '</small></span></label>';
  }).join("");
  const futureStyles = styleOptions.filter((option) => option.disabled).map((option) =>
    '<span>' + option.value.replaceAll("&", "&amp;") + '</span>').join("");
  styleChoices.innerHTML = '<fieldset class="planner-style-choices"><legend class="sr-only">' + label("Trip interests", "اهتمامات الرحلة") +
    '</legend><p>' + (personal ? label("Choose the things you want to do in Jordan.", "اختار الأشياء اللي بتحب تعملها بالأردن.") : label("Choose one or more interests. We’ll look for offers in each one.", "اختاري اهتمام واحد أو أكثر، ورح نبحث عن عروض بكل اهتمام.")) +
    '</p><div class="planner-style-tiles">' + activeTiles + '</div></fieldset>' +
    (futureStyles ? '<div class="planner-future-styles"><strong>' + comingSoon + '</strong>' + futureStyles + '</div>' : '') +
    '<p class="planner-style-error" data-style-error role="status"></p>';
  const styleInputs = [...styleChoices.querySelectorAll("[name=journeyStyles]")];
  const selectedStyles = () => styleInputs.filter((input) => input.checked && !input.disabled).map((input) => input.value);
  const defaultStyle = availableStyles.values().next().value;
  function restoreStyles(values) {
    const chosen = new Set((values || []).filter((value) => availableStyles.has(value)));
    if (!chosen.size) chosen.add(defaultStyle);
    for (const input of styleInputs) input.checked = chosen.has(input.value);
    if (!chosen.has(styleField.value)) styleField.value = chosen.values().next().value;
    styleChoices.querySelector("[data-style-error]").textContent = "";
  }
  styleChoices.addEventListener("change", () => {
    const choices = selectedStyles();
    if (!choices.includes(styleField.value)) styleField.value = choices[0] || defaultStyle;
    styleChoices.querySelector("[data-style-error]").textContent = "";
    styleField.dispatchEvent(new Event("change", { bubbles: true }));
  });

  const panels = personal ? [routePanel,stylePanel] : [...form.querySelectorAll("[data-planner-step-panel]")];
  if (!personal) panels.forEach((panel, index) => {
    const channel = index < 3
      ? label("Book through Booking.com", "الحجز عبر Booking.com")
      : label("Book supplier experiences through Roamly", "حجز تجارب المورّدين عبر روملي");
    panel.querySelector(".planner-step-heading").insertAdjacentHTML("afterend",
      '<p class="planner-booking-channel">' + channel + '</p>');
  });
  nextLabels.forEach((copy, index) => { panels[index].querySelector("[data-journey-next]").innerHTML = label(...copy); });
  progress.innerHTML = '<p class="planner-progress-current" data-progress-current aria-live="polite"></p><ol class="planner-flight-track">' + stages.map((stage, index) =>
    '<li><button type="button" data-journey-step="' + index + '"><span class="planner-flight-dot"></span>' +
    '<span class="planner-flight-label">' + label(...stage) + '</span></button></li>').join("") +
    '</ol><span class="planner-flight-plane" aria-hidden="true"><i class="fa-solid fa-plane"></i></span>';
  let current = 0;
  let reached = 0;
  let offersReady = false;
  form.noValidate = true;
  const stopList = form.querySelector("[data-stop-list]");
  const stopPickers = new Map();
  let stopNumber = 0;
  const preferenceNames = ["stayBudget", "stayStars", "stayDistance", "stayRooms", "stayAmenity",
    "transportMode", "airportTransfer", "homeTransfer", "airportBudget", "betweenStops", "transportBudget",
    "flightCabin", "flightBudget", "flightBaggage", "flightChildren", "flightInfants", "departureAirport", "arrivalAirport", "returnAirport"];

  for (let days = 1; days <= 10; days++) {
    if (![...form.elements.duration.options].some((entry) => parseInt(entry.value, 10) === days)) {
      form.elements.duration.add(new Option(String(days), String(days)));
    }
  }
  [...form.elements.duration.options].sort((a, b) => parseInt(a.value, 10) - parseInt(b.value, 10))
    .forEach((entry) => form.elements.duration.append(entry));

  function addStop(value = {}) {
    if (stopList.children.length >= 9) return;
    const row = document.createElement("div");
    row.className = "planner-stop-row";
    const id = "journey-extra-stop-" + ++stopNumber;
    row.innerHTML = '<div class="field"><label class="field__label" for="' + id + '">' + label("City or place", "مدينة أو مكان") +
      '</label><div class="destination-combobox"><input class="input" id="' + id +
      '" data-stop-city maxlength="100" autocomplete="off" role="combobox" aria-autocomplete="list" aria-expanded="false" aria-controls="' +
      id + '-list" required><button class="destination-toggle" id="' + id + '-toggle" type="button" aria-expanded="false" aria-controls="' +
      id + '-list"><i class="fa-solid fa-chevron-down" aria-hidden="true"></i><span class="sr-only">' +
      label("Show places in the selected country", "اعرض الأماكن بالبلد المختار") +
      '</span></button><div class="destination-suggestions" id="' + id + '-list" role="listbox" aria-label="Destinations" hidden></div></div></div>' +
      '<label class="field"><span class="field__label">' + label("Days here", "الأيام هون") +
      '</span><input class="input" type="number" min="1" max="9" value="1" required data-stop-days></label>' +
      '<button class="btn btn--soft" type="button" data-remove-stop>' + label("Remove", "إزالة") + '</button>';
    const city = row.querySelector("[data-stop-city]");
    city.value = value.destination || "";
    city.dataset.chosenDestination = city.value;
    row.querySelector("[data-stop-days]").value = value.days || "1";
    stopList.append(row);
    const controller = new AbortController();
    const scope = window.initDestinationAutocomplete(id, id + "-list", id + "-toggle", {
      primary: form.elements.destination, signal: controller.signal,
    });
    stopPickers.set(row, { controller, scope });
    city.addEventListener("change", () => form.dispatchEvent(new Event("input", { bubbles: true })));
    localize();
    updateRoute();
    return row;
  }

  function removeStop(row) {
    stopPickers.get(row)?.controller.abort();
    stopPickers.delete(row);
    row.remove();
  }

  const shift = (date, days) => {
    const result = new Date(date + "T12:00:00Z");
    if (Number.isNaN(result.valueOf())) return "";
    result.setUTCDate(result.getUTCDate() + days);
    return result.toISOString().slice(0, 10);
  };
  const daysTotal = () => parseInt(form.elements.duration.value, 10) || 6;
  function extraStops() {
    return [...stopList.children].map((row) => ({
      destination: row.querySelector("[data-stop-city]").value.trim(),
      days: Number(row.querySelector("[data-stop-days]").value),
    }));
  }
  function firstDays() {
    return daysTotal() - extraStops().reduce((total, stop) => total + stop.days, 0);
  }
  const allStops = () => [{ destination: form.elements.destination.value.trim(), days: firstDays() }, ...extraStops()];
  const ageHost = form.querySelector("[data-flight-child-ages]");
  const count = (name) => Math.max(0, Number(form.elements[name].value) || 0);
  const partyCount = () => count("travelers") + count("flightChildren") + count("flightInfants");
  function updateFlightParty(ages = [...ageHost.querySelectorAll("select")].map((field) => field.value)) {
    const children = Math.min(19, Math.floor(count("flightChildren")));
    if (ageHost.childElementCount !== children) {
      ageHost.innerHTML = Array.from({ length: children }, (_, index) =>
        select("flightChildAge" + index, "Age of child " + (index + 1), "عمر الطفل " + (index + 1),
          [["", ""], ...Array.from({ length: 18 }, (_, age) => [String(age), String(age)])])).join("");
    }
    [...ageHost.querySelectorAll("select")].forEach((field, index) => {
      field.required = true;
      field.options[0].removeAttribute("data-journey-label");
      field.options[0].textContent = tr("Choose age", "اختاري العمر");
      field.value = ages[index] ?? "";
    });
    ageHost.hidden = !children;
    form.elements.flightInfants.setCustomValidity(count("flightInfants") > count("travelers")
      ? tr("Choose no more than one lap infant per adult.", "اختاري رضيع واحد على الحضن كحد أقصى لكل بالغ.") : "");
    form.elements.flightChildren.setCustomValidity(partyCount() > 20
      ? tr("This planner supports up to 20 travelers.", "المخطّط بدعم لحد ٢٠ مسافر.") : "");
    travelersPanel.querySelector("[data-flight-party-summary]").textContent =
      partyCount() + tr(partyCount() === 1 ? " traveler · " : " travelers · ", " مسافر · ") +
      (window.RoamlyI18n?.translate(form.elements.flightCabin.value) || form.elements.flightCabin.value);
    for (const button of cabinChoices.querySelectorAll("button")) {
      button.setAttribute("aria-pressed", String(button.dataset.flightCabinChoice === form.elements.flightCabin.value));
    }
    for (const control of partyInputs) {
      const min = Number(control.min);
      const max = control.name === "flightInfants" ? count("travelers") : Number(control.max);
      for (const button of control.parentElement.querySelectorAll("button")) {
        const decrease = Number(button.dataset.partyChange) < 0;
        button.disabled = decrease ? count(control.name) <= min : count(control.name) >= max || partyCount() >= 20;
        const name = control.closest("label").querySelector(".field__label").textContent;
        button.setAttribute("aria-label", (decrease ? tr("Decrease ", "قلّلي ") : tr("Increase ", "زيدي ")) + name);
      }
    }
    localize();
  }
  const airports = window.RoamlyAirports.mount(form, allStops);
  const stays = window.RoamlyStays.mount(form, allStops);
  const transport = window.RoamlyTransport.mount(form, allStops);
  function updateRoute() {
    updateFlightParty();
    const returnDate = form.elements.flightReturnDate;
    const start = form.elements.travelDate.value;
    returnDate.min = start ? shift(start, extraStops().reduce((days, stop) => days + stop.days, 0)) : "";
    returnDate.max = start ? shift(start, 9) : "";
    if (document.activeElement !== returnDate) returnDate.value = start ? shift(start, daysTotal() - 1) : "";
    const valid = firstDays() > 0;
    if (!personal) airports.render();
    const notice = route.querySelector("[data-route-note]");
    notice.textContent = !valid ? tr("Leave at least one day for the first destination.", "خلّي يوم واحد على الأقل للوجهة الأولى.") :
      stopList.children.length ? tr("Days at the first destination: ", "أيام الوجهة الأولى: ") + firstDays() : "";
    route.querySelector("[data-add-stop]").disabled = firstDays() <= 1;
    return valid;
  }
  function display(index, focus = false) {
    current = index;
    reached = Math.max(reached, index);
    form.hidden = index >= panels.length;
    progress.querySelector("[data-progress-current]").textContent =
      tr("Step ", "الخطوة ") + (index + 1) + " / " + stages.length + " · " + tr(...stages[index]);
    const stops = [form.elements.destination.value.trim(), ...extraStops().map((stop) => stop.destination)].filter(Boolean);
    const departure = form.elements.travelDate.value;
    const arrival = form.elements.flightReturnDate.value;
    const dates = new Intl.DateTimeFormat(ar() ? "ar-JO" : "en", { dateStyle: "medium", timeZone: "UTC" });
    const period = departure && arrival && arrival >= departure
      ? dates.formatRange(new Date(departure + "T12:00:00Z"), new Date(arrival + "T12:00:00Z")) : "";
    for (const summary of form.querySelectorAll("[data-stage-route]")) {
      summary.hidden = !stops.length;
      summary.querySelector("bdi").textContent = stops.join(" → ");
      summary.querySelector("small").textContent = [period, partyCount() +
        tr(partyCount() === 1 ? " traveler" : " travelers", " مسافر")].filter(Boolean).join(" · ");
    }
    panels.forEach((panel, i) => { panel.hidden = i !== Math.min(index, panels.length - 1); });
    if (panels[index] === stayPanel) stays.render();
    if (panels[index] === transportPanel) transport.render();
    if (panels[index] === stylePanel) form.dispatchEvent(new Event("roamly:interests"));
    progress.querySelectorAll("li").forEach((item, i) => {
      item.classList.toggle("is-complete", i < index);
      const button = item.firstElementChild;
      button.disabled = i === panels.length ? !offersReady : i === stages.length - 1 ? i !== index : i > reached;
      if (i === index) button.setAttribute("aria-current", "step");
      else button.removeAttribute("aria-current");
    });
    positionPlane();
    if (focus && panels[index]) {
      document.getElementById("planner-offers").hidden = true;
      document.getElementById("plan").hidden = true;
      (personal ? progress : panels[index]).scrollIntoView({ block: "start" });
      const heading = panels[index].querySelector("h3");
      heading.tabIndex = -1;
      heading.focus({ preventScroll: true });
    }
  }

  function positionPlane() {
    const marker = progress.querySelector("[aria-current] .planner-flight-dot");
    if (!marker) return;
    const dot = marker.getBoundingClientRect();
    const container = progress.getBoundingClientRect();
    progress.style.setProperty("--plane-x", dot.left - container.left + dot.width / 2 + "px");
    progress.style.setProperty("--plane-y", dot.top - container.top + dot.height / 2 + "px");
  }

  function validate(index) {
    if (panels[index] === stylePanel && !selectedStyles().length) {
      display(index, true);
      styleChoices.querySelector("[data-style-error]").textContent = tr("Choose at least one trip style.", "اختاري ستايل واحد على الأقل.");
      styleInputs.find((input) => !input.disabled)?.focus({ preventScroll: true });
      return false;
    }
    const isRoute = panels[index] === routePanel;
    if (isRoute && !updateRoute()) {
      display(index, true);
      return false;
    }
    if (isRoute) {
      const cities = [form.elements.destination, ...stopList.querySelectorAll("[data-stop-city]")];
      for (const city of cities) city.value = city.value.trim();
      for (const [row, picker] of stopPickers) {
        const input = row.querySelector("[data-stop-city]");
        const country = picker.scope();
        const selected = input.value === input.dataset.chosenDestination && country.name &&
          input.value.toLowerCase().endsWith(", " + country.name.toLowerCase()) &&
          input.value.toLowerCase() !== form.elements.destination.value.toLowerCase();
        input.setCustomValidity(!input.value || selected ? "" : tr(
          "Choose a different city or place from the list for this country.",
          "اختاري مدينة أو مكان مختلف من قائمة هالبلد."));
      }
    }
    const invalid = [...panels[index].querySelectorAll("input,select,textarea")].find((input) => !input.checkValidity());
    if (invalid) {
      display(index);
      invalid.closest("details")?.setAttribute("open", "");
      invalid.reportValidity();
      return false;
    }
    return true;
  }

  function advance() {
    if (current >= panels.length - 1 || !validate(current)) return;
    display(current + 1, true);
  }

  form.addEventListener("click", (event) => {
    const cabin = event.target.closest("[data-flight-cabin-choice]");
    if (cabin) {
      form.elements.flightCabin.value = cabin.dataset.flightCabinChoice;
      form.elements.flightCabin.dispatchEvent(new Event("input", { bubbles: true }));
    }
    const partyButton = event.target.closest("[data-party-change]");
    if (partyButton) {
      const control = partyButton.parentElement.querySelector("input");
      control.value = count(control.name) + Number(partyButton.dataset.partyChange);
      control.dispatchEvent(new Event("input", { bubbles: true }));
    }
    if (event.target.closest("[data-journey-next]")) advance();
    if (event.target.closest("[data-journey-back]")) display(current - 1, true);
    if (event.target.closest("[data-add-stop]")) addStop()?.querySelector(".destination-toggle").click();
    if (event.target.closest("[data-remove-stop]")) {
      removeStop(event.target.closest(".planner-stop-row"));
      updateRoute();
      form.dispatchEvent(new Event("input", { bubbles: true }));
    }
  });
  document.addEventListener("pointerdown", (event) => {
    if (!travelersPanel.contains(event.target)) travelersPanel.open = false;
  });
  travelersPanel.addEventListener("keydown", (event) => {
    if (event.key !== "Escape" || !travelersPanel.open) return;
    travelersPanel.open = false;
    travelersPanel.querySelector("summary").focus();
  });
  form.elements.flightReturnDate.addEventListener("change", (event) => {
    const field = event.target;
    if (!field.reportValidity() || !form.elements.travelDate.value) return;
    const days = 1 + Math.round((Date.parse(field.value) - Date.parse(form.elements.travelDate.value)) / 86400000);
    const match = [...duration.options].find((entry) => parseInt(entry.value, 10) === days);
    if (match) {
      duration.value = match.value;
      duration.dispatchEvent(new Event("input", { bubbles: true }));
    }
  });
  form.addEventListener("input", () => {
    offersReady = false;
    reached = Math.min(reached, current);
    for (const button of progress.querySelectorAll("[data-journey-step]")) {
      if (Number(button.dataset.journeyStep) > reached) button.disabled = true;
    }
    updateRoute();
  });
  form.elements.destination.addEventListener("change", () => {
    form.dispatchEvent(new Event("input", { bubbles: true }));
  });
  progress.addEventListener("click", (event) => {
    const step = event.target.closest("[data-journey-step]");
    if (!step || step.disabled) return;
    const index = Number(step.dataset.journeyStep);
    if (index === panels.length) window.dispatchEvent(new Event(personal ? "roamly:traveler-options" : "roamly:reviewoffers"));
    else if (index < panels.length) display(index, true);
  });
  const travelerFlow = form.closest(".jordan-traveler-flow");
  const startPlanner = travelerFlow?.querySelector("[data-start-planner]");
  const exitPlanner = travelerFlow?.querySelector("[data-exit-planner]");
  function setPlannerEngaged(engaged) {
    if (!startPlanner || !exitPlanner) return;
    travelerFlow.toggleAttribute("data-planner-engaged", engaged);
    startPlanner.setAttribute("aria-expanded", String(engaged));
    exitPlanner.hidden = !engaged;
  }

  const entryParams = new URLSearchParams(location.search);
  if (location.hash === "#planner-options" || ["destination", "resume", "resumePlan", "conciergeId", "editTrip"].some((key) => entryParams.has(key))) {
    setPlannerEngaged(true);
  }

  exitPlanner?.addEventListener("click", (event) => {
    event.preventDefault();
    setPlannerEngaged(false);
    startPlanner.focus();
  });

  document.addEventListener("click", (event) => {
    if (event.target.closest('a[href="#planner-options"]')) {
      setPlannerEngaged(true);
      event.preventDefault();
      display(panels.indexOf(routePanel), true);
    }
  });
  document.addEventListener("roamly:languagechange", () => { localize(); updateRoute(); display(current); });
  new ResizeObserver(positionPlane).observe(progress);
  window.addEventListener("roamly:traveler-options", () => { offersReady = true; display(panels.length); });
  window.addEventListener("roamly:offersrequested", () => { offersReady = true; display(panels.length); });
  window.addEventListener("roamly:editoffers", () => display(panels.length));
  window.addEventListener("roamly:editinterests", () => display(panels.indexOf(stylePanel), true));
  window.addEventListener("roamly:planrendered", () => { setPlannerEngaged(true); offersReady = true; display(stages.length - 1); });
  display(0);
  localize();

  window.RoamlyJourney = {
    advance,
    showReview: () => display(panels.length - 1),
    onReview: () => current >= panels.length - 1,
    selectedStyles,
    partyCount,
    translate(value) {
      const entry = labels.find(([en]) => en === value);
      return entry ? tr(...entry) : window.RoamlyI18n?.translate(value) || value;
    },
    validate: () => panels.every((_, index) => validate(index)),
    reset() {
      for (const row of stopPickers.keys()) removeStop(row);
      stays.restore([]);
      transport.restore([]);
      restoreStyles([defaultStyle]);
      reached = 0;
      display(0);
      updateRoute();
    },
    values() {
      return {
        stops: allStops(),
        stays: personal ? [] : stays.values(),
        rides: personal ? [] : transport.values(),
        styles: selectedStyles(),
        preferences: {
          ...Object.fromEntries(preferenceNames.map((name) => [name,
            name === "betweenStops" && !stopList.children.length ? "" : form.elements[name].value.trim()])),
          flightAdults: form.elements.travelers.value,
          flightChildrenAges: [...ageHost.querySelectorAll("select")].map((field) => field.value),
        },
      };
    },
    restore(values) {
      if (!values) return;
      for (const row of stopPickers.keys()) removeStop(row);
      (values.stops || []).slice(1).forEach(addStop);
      restoreStyles(values.styles?.length ? values.styles : [styleField.value]);
      for (const name of preferenceNames) {
        if (typeof values.preferences?.[name] === "string") form.elements[name].value = values.preferences[name];
      }
      if (values.preferences?.flightAdults) form.elements.travelers.value = values.preferences.flightAdults;
      updateFlightParty(values.preferences?.flightChildrenAges || []);
      stays.restore(values.stays || []);
      transport.restore(values.rides || []);
      airports.restore(values.preferences || {});
      updateRoute();
    },
    stopForDay(values, day) {
      let start = 0;
      return (values.stops || []).find((stop) => {
        start += stop.days;
        return day < start;
      })?.destination || values.destination;
    },
    matchesOfferTrip(service, values) {
      return (!service.currency || service.currency === "USD") &&
        (!Number(service.capacity) || Number(service.capacity) >= Number(values.travelers)) &&
        Boolean(this.offerWindow(service, values, window.RoamlyCommerce.matchesPlannerDestination));
    },
    offerWindow(service, values, matchesDestination) {
      let offset = 0;
      const start = values.date || values.travelDate;
      const stops = values.stops?.length ? values.stops : [{ destination: values.destination, days: values.days || parseInt(values.duration, 10) || 6 }];
      for (const stop of stops) {
        if (matchesDestination(service, stop.destination)) {
          return { destination: stop.destination, min: shift(start, offset), max: shift(start, offset + stop.days - 1) };
        }
        offset += stop.days;
      }
      return null;
    },
  };
})();
