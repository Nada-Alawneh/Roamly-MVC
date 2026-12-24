/* ==========================================================================
   Roamly - page behaviour
   ========================================================================== */

var PER_PERSON = { 
  flights: 300, 
  hotel: 225, 
  transfers: 45, 
  tickets: 50 
};

var roamlyCurrency = { code: "USD", rates: { USD: 1 }, loaded: false, failed: false };
var roamlyCurrencyFallback = "USD EUR GBP JOD AED SAR QAR KWD BHD OMR EGP TRY CAD AUD NZD CHF CNY JPY KRW INR PKR BDT LKR IDR MYR SGD THB PHP VND HKD TWD MAD TND DZD ILS LBP IQD IRR ZAR NGN KES GHS UGX TZS ETB BRL MXN ARS CLP COP PEN UYU PLN CZK HUF RON BGN SEK NOK DKK ISK RUB UAH GEL AZN AMD KZT UZS NPR AFN MVR MUR XOF XAF XCD XPF ALL BAM RSD MKD MDL BYN DOP CRC GTQ HNL NIO PAB BOB PYG JMD TTD BBD BSD BZD FJD PGK WST TOP VUV SBD MNT KHR LAK MMK MOP MZN AOA ZMW ZWL MWK RWF BIF DJF SOS SDG SSP LYD MRU SLL GMD GNF CDF CVE STN ERN SZL LSL NAD BWP SCR KMF MGA MRO YER SYP TJS TMT KGS TTD".split(" ");

function selectedCurrencyCode() {
  try { return localStorage.getItem("roamlyCurrency") || "USD"; } catch (error) { return "USD"; }
}

function currencyFormatter(amount, fractionDigits) {
  var code = roamlyCurrency.code || "USD";
  var rate = roamlyCurrency.rates[code] || 1;
  var options = { style: "currency", currency: code };
  if (fractionDigits === true) options.maximumFractionDigits = new Intl.NumberFormat(undefined, { style: "currency", currency: code }).resolvedOptions().maximumFractionDigits;
  else options.maximumFractionDigits = 0;
  try { return new Intl.NumberFormat(undefined, options).format(amount * rate); }
  catch (error) { return "$" + (amount * rate).toLocaleString("en-US"); }
}

function usd(number, hasCents) {
  return currencyFormatter(number, hasCents === true);
}

function initCurrencySelector() {
  var triggers = document.querySelectorAll(".currency-switch-btn");
  if (!triggers.length) return;
  var code = selectedCurrencyCode();
  var dialog = document.createElement("dialog");
  dialog.className = "currency-dialog";
  dialog.setAttribute("aria-labelledby", "currency-dialog-title");
  dialog.innerHTML = '<div class="currency-dialog__top"><span class="currency-dialog__icon"><i class="fa-solid fa-coins" aria-hidden="true"></i></span><button class="currency-dialog__close" type="button" aria-label="Close currency picker"><i class="fa-solid fa-xmark" aria-hidden="true"></i></button></div><p class="currency-dialog__eyebrow">YOUR DISPLAY PREFERENCE</p><h2 id="currency-dialog-title">Choose your currency</h2><p class="currency-dialog__lead">Prices across Roamly will be shown in your selected currency.</p><label class="currency-dialog__search"><i class="fa-solid fa-magnifying-glass" aria-hidden="true"></i><input type="search" autocomplete="off" placeholder="Search by country, name, or code" aria-label="Search currencies"></label><p class="currency-dialog__status" data-currency-status role="status" aria-live="polite">Loading exchange rates…</p><div class="currency-dialog__list" role="listbox" aria-label="Available currencies"></div><p class="currency-dialog__attribution">Indicative daily rates by <a href="https://www.exchangerate-api.com" target="_blank" rel="noopener noreferrer">ExchangeRate-API</a></p>';
  document.body.appendChild(dialog);
  var search = dialog.querySelector("input");
  var list = dialog.querySelector(".currency-dialog__list");
  var status = dialog.querySelector("[data-currency-status]");
  var names = typeof Intl.DisplayNames === "function" ? new Intl.DisplayNames([navigator.language || "en"], { type: "currency" }) : null;
  var fallbackRates = null;
  try { fallbackRates = JSON.parse(localStorage.getItem("roamlyCurrencyRatesUSD") || "null"); } catch (error) { fallbackRates = null; }

  function symbolFor(currencyCode) {
    try {
      return new Intl.NumberFormat(undefined, { style: "currency", currency: currencyCode, maximumFractionDigits: 0 }).formatToParts(0).filter(function (part) { return part.type === "currency"; }).map(function (part) { return part.value; }).join("");
    } catch (error) { return currencyCode; }
  }

  function labelFor(currencyCode) {
    var name = currencyCode;
    if (names) { try { name = names.of(currencyCode) || currencyCode; } catch (error) {} }
    return { name: name, symbol: symbolFor(currencyCode) };
  }

  function updateTriggerLabels() {
    var symbol = symbolFor(roamlyCurrency.code);
    triggers.forEach(function (trigger) {
      var value = trigger.querySelector("strong");
      if (value) value.textContent = roamlyCurrency.code + " (" + symbol + ")";
      else trigger.appendChild(document.createTextNode(" " + roamlyCurrency.code + " (" + symbol + ")"));
    });
  }

  function convertStaticPrices() {
    var priceAreas = document.querySelectorAll(".price, .deal-card__price, .plan-card__price");
    priceAreas.forEach(function (area) {
      var walker = document.createTreeWalker(area, NodeFilter.SHOW_TEXT);
      var textNodes = [];
      while (walker.nextNode()) if (/\$\s*[\d,]+(?:\.\d+)?/.test(walker.currentNode.nodeValue)) textNodes.push(walker.currentNode);
      textNodes.forEach(function (node) {
        if (node.__roamlyUsdSource === undefined) node.__roamlyUsdSource = node.nodeValue;
        node.nodeValue = node.__roamlyUsdSource.replace(/\$\s*([\d,]+(?:\.\d+)?)/g, function (match, value) {
          return currencyFormatter(Number(value.replace(/,/g, "")), /\.\d+/.test(value));
        });
      });
    });
  }

  function applyCurrency() {
    updateTriggerLabels();
    convertStaticPrices();
    document.dispatchEvent(new CustomEvent("roamly:currencychange", { detail: { code: roamlyCurrency.code } }));
  }

  function renderCurrencies(filter) {
    var codes = Array.from(new Set(Object.keys(roamlyCurrency.rates).concat(roamlyCurrencyFallback))).sort(function (a, b) {
      return labelFor(a).name.localeCompare(labelFor(b).name);
    });
    var query = filter.trim().toLocaleLowerCase();
    list.textContent = "";
    codes.filter(function (currencyCode) {
      var item = labelFor(currencyCode);
      return !query || currencyCode.toLowerCase().includes(query) || item.name.toLocaleLowerCase().includes(query) || item.symbol.toLocaleLowerCase().includes(query);
    }).forEach(function (currencyCode) {
      var item = labelFor(currencyCode);
      var button = document.createElement("button");
      button.type = "button";
      button.className = "currency-option" + (currencyCode === roamlyCurrency.code ? " is-selected" : "");
      button.setAttribute("role", "option");
      button.setAttribute("aria-selected", String(currencyCode === roamlyCurrency.code));
      var details = document.createElement("span");
      details.className = "currency-option__details";
      var name = document.createElement("strong");
      name.textContent = item.name;
      var iso = document.createElement("small");
      iso.textContent = currencyCode;
      details.append(name, iso);
      var symbol = document.createElement("span");
      symbol.className = "currency-option__symbol";
      symbol.textContent = item.symbol;
      var check = document.createElement("i");
      check.className = "fa-solid fa-check";
      check.setAttribute("aria-hidden", "true");
      check.hidden = currencyCode !== roamlyCurrency.code;
      button.append(details, symbol, check);
      button.addEventListener("click", function () {
        roamlyCurrency.code = currencyCode;
        try { localStorage.setItem("roamlyCurrency", currencyCode); } catch (error) {}
        applyCurrency();
        renderCurrencies(search.value);
        dialog.close();
      });
      list.appendChild(button);
    });
    if (!list.children.length) {
      var none = document.createElement("p");
      none.className = "currency-dialog__no-results";
      none.textContent = "No currencies match that search. Try a country name or 3-letter code.";
      list.appendChild(none);
    }
  }

  function useRateData(data) {
    if (!data || data.result !== "success" || !data.rates) return false;
    roamlyCurrency.rates = data.rates;
    roamlyCurrency.loaded = true;
    var refreshAt = (data.time_next_update_unix || Math.floor(Date.now() / 1000) + 86400) * 1000;
    try { localStorage.setItem("roamlyCurrencyRatesUSD", JSON.stringify({ rates: data.rates, refreshAt: refreshAt })); } catch (error) {}
    status.textContent = "Rates updated daily. Search " + Object.keys(data.rates).length + " available currencies.";
    renderCurrencies(search.value);
    applyCurrency();
    return true;
  }

  if (fallbackRates && fallbackRates.rates && fallbackRates.refreshAt > Date.now()) useRateData({ result: "success", rates: fallbackRates.rates, time_next_update_unix: Math.floor(fallbackRates.refreshAt / 1000) });
  roamlyCurrency.code = code;
  updateTriggerLabels();
  renderCurrencies("");
  if (!roamlyCurrency.loaded) {
    fetch("https://open.er-api.com/v6/latest/USD").then(function (response) {
      if (!response.ok) throw new Error("Exchange rate request failed");
      return response.json();
    }).then(function (data) {
      if (!useRateData(data)) throw new Error("No exchange rates available");
    }).catch(function () {
      roamlyCurrency.failed = true;
      status.textContent = "Exchange rates could not load. Prices are still displayed in USD.";
      list.querySelectorAll(".currency-option").forEach(function (option) {
        if (option.getAttribute("aria-selected") !== "true") option.disabled = true;
      });
    });
  }

  triggers.forEach(function (trigger) {
    trigger.addEventListener("click", function () {
      renderCurrencies(search.value);
      dialog.showModal();
      search.focus();
    });
  });
  dialog.querySelector(".currency-dialog__close").addEventListener("click", function () { dialog.close(); });
  dialog.addEventListener("click", function (event) { if (event.target === dialog) dialog.close(); });
  search.addEventListener("input", function () { renderCurrencies(search.value); });
  applyCurrency();
}

function initMenu() {
  var toggleButton = document.querySelector("[data-menu-toggle]");
  if (toggleButton === null) { return; }
  var header = toggleButton.closest(".site-header");
  toggleButton.addEventListener("click", function () {
    var isOpen = header.toggleAttribute("data-open");
    if (isOpen === true) { toggleButton.setAttribute("aria-expanded", "true"); }
    else { toggleButton.setAttribute("aria-expanded", "false"); }
  });
  header.addEventListener("keydown", function (event) {
    if (event.key !== "Escape") return;
    const disclosure = event.target.closest("details[open]");
    if (disclosure) {
      disclosure.open = false;
      disclosure.querySelector("summary")?.focus();
    } else if (header.hasAttribute("data-open")) {
      header.removeAttribute("data-open");
      toggleButton.setAttribute("aria-expanded", "false");
      toggleButton.focus();
    } else return;
    event.preventDefault();
  });
}

function initDialogs() {
  document.addEventListener("click", function (event) {
    var openButton = event.target.closest("[data-dialog-open]");
    if (openButton !== null) {
      event.preventDefault();
      var dialogId = openButton.getAttribute("data-dialog-open");
      var targetDialog = document.getElementById(dialogId);
      if (targetDialog !== null) { targetDialog.showModal(); }
      return;
    }
    var closeButton = event.target.closest("[data-dialog-close]");
    if (closeButton !== null) {
      var dialogToClose = closeButton.closest("dialog");
      if (dialogToClose !== null) { dialogToClose.close(); }
    }
  });

  var allDialogs = document.querySelectorAll("dialog.modal");
  for (var i = 0; i < allDialogs.length; i++) {
    allDialogs[i].addEventListener("click", function (event) {
      if (event.target === this) { this.close(); }
    });
  }
}

function initWelcomeFilm() {
  var dialog = document.getElementById("welcome-film");
  if (!dialog) { return; }
  var video = dialog.querySelector("video");
  var trigger = document.querySelector('[data-dialog-open="welcome-film"]');
  if (trigger && video) {
    trigger.addEventListener("click", function () {
      if (!dialog.dataset.captionsInitialized) {
        const preferredTrack = Array.from(video.textTracks).find((track) => track.language === document.documentElement.lang);
        if (preferredTrack) preferredTrack.mode = "showing";
        dialog.dataset.captionsInitialized = "true";
      }
      video.currentTime = 0;
      var playback = video.play();
      if (playback && typeof playback.catch === "function") playback.catch(function () {});
    });
  }
  dialog.addEventListener("close", function () {
    if (!video) { return; }
    video.pause();
    video.currentTime = 0;
  });
}

function plannerEssentials(travelers, preferences = {}, days = 1, stays = [], rides = []) {
  var roomBudget = Number(preferences.stayBudget);
  var rooms = Math.min(20, Math.max(1, Number(preferences.stayRooms) || 1));
  var nights = Math.max(0, days - 1);
  var nightEstimate = roomBudget > 0 ? roomBudget * rooms : 0;
  var selectedNights = stays.reduce(function (sum, stay) { return sum + stay.nights; }, 0);
  var hotel = stays.reduce(function (sum, stay) { return sum + stay.rate * stay.nights * rooms; }, 0) +
    Math.max(0, nights - selectedNights) * nightEstimate;
  var rentalQuoteNeeded = preferences.transportMode === "Self-drive rental" && !preferences.transportBudget && !rides.length;
  var transportEstimate = preferences.transportBudget !== undefined && preferences.transportBudget !== "" &&
    Number(preferences.transportBudget) >= 0 ? Number(preferences.transportBudget) : rentalQuoteNeeded ? 0 : PER_PERSON.transfers * travelers;
  var coveredDays = rides.reduce(function (sum, ride) { return sum + ride.days; }, 0);
  var transfers = rides.reduce(function (sum, ride) { return sum + ride.total; }, 0) +
    transportEstimate * Math.max(0, days - coveredDays) / Math.max(1, days);
  var flightQuoteNeeded = !preferences.flightBudget;
  var flightRate = Number(preferences.flightBudget) || 0;
  var airportTransfers = Number(preferences.airportBudget) || 0;
  return [
    ["Round-trip airfare", "تذاكر الذهاب والعودة", flightRate * travelers, flightQuoteNeeded],
    ...(preferences.airportBudget ? [["Airport transfers", "توصيلات المطارات", airportTransfers]] : []),
    ...((roomBudget > 0 || stays.length) ? [["Accommodation", "الإقامة", hotel]] : []),
    ...((preferences.transportMode || preferences.transportBudget || rides.length)
      ? [["Local and intercity transport", "التنقّل المحلي وبين المدن", transfers, rentalQuoteNeeded]] : []),
  ].map(function (line) {
    return { en: line[0], ar: line[1], cents: Math.round(line[2] * 100), pending: Boolean(line[3]) };
  });
}

function renderQuote(travelers) {
  // Never divide by zero / NaN, whatever the caller passes in
  travelers = parseInt(travelers, 10);
  if (isNaN(travelers) || travelers < 1) { travelers = 1; }

  var perPersonTotal = PER_PERSON.flights + PER_PERSON.hotel + PER_PERSON.transfers + PER_PERSON.tickets;
  var totalAmount = perPersonTotal * travelers;
  // Split Bill = total amount divided by the number of travelers
  var splitPerPerson = totalAmount / travelers;
  var adultText = (travelers === 1) ? "Adult" : "Adults";

  var values = {};
  values["flights"] = usd(PER_PERSON.flights * travelers);
  values["hotel"] = usd(PER_PERSON.hotel * travelers);
  values["transfers"] = usd(PER_PERSON.transfers * travelers);
  values["tickets"] = usd(PER_PERSON.tickets * travelers);
  values["travelers"] = String(travelers);
  values["total"] = usd(totalAmount);
  values["total-cents"] = usd(totalAmount, true);
  values["total-label"] = "Total (For " + travelers + ")";
  values["per-person"] = usd(splitPerPerson, true) + " per person";
  values["split-formula"] = usd(totalAmount, true) + " / " + travelers + (travelers === 1 ? " traveler" : " travelers");
  values["party"] = travelers + " " + adultText;

  // One update path: every [data-quote] element (including Split Bill's
  // data-quote="per-person") is filled from the values map, synchronously.
  var elements = document.querySelectorAll("[data-quote]");
  for (var i = 0; i < elements.length; i++) {
    var el = elements[i];
    var key = el.getAttribute("data-quote");
    if (values[key] !== undefined) {
      el.textContent = values[key];
    }
  }
  updatePaymentSummary();
}

function updatePaymentSummary() {
  var checkout = document.getElementById("checkout");
  if (!checkout) { return; }
  var selected = checkout.querySelector('input[name="payment-option"]:checked');
  var isSplit = selected && selected.value === "split";
  var total = checkout.querySelector('[data-quote="total-cents"]');
  var perPerson = checkout.querySelector('[data-quote="per-person"]');
  var amount = checkout.querySelector("[data-payment-amount]");
  var label = checkout.querySelector("[data-payment-label]");
  var detail = checkout.querySelector("[data-payment-detail]");
  var splitNote = checkout.querySelector("[data-split-payment-note]");
  var continueButton = checkout.querySelector("[data-payment-continue]");
  if (!amount || !total) { return; }
  var bookingParams = new URLSearchParams(window.location.search), bookingId = bookingParams.get("bookingId"), confirmedBooking = null;
  if (bookingId && window.RoamlyPlatform) {
    var travelerEmail = RoamlyPlatform.email() || sessionStorage.getItem("roamlyMarketplaceGuestEmail");
    confirmedBooking = RoamlyPlatform.read("roamly-market-requests", []).find(function (request) {
      return request.id === bookingId && request.travelerEmail === travelerEmail && request.travelerConfirmedAt &&
        request.status === "Confirmed";
    });
  }
  checkout.toggleAttribute("data-provider-only", Boolean(confirmedBooking));
  if (confirmedBooking) {
    var agreedAmount = Number(confirmedBooking.agreedPrice) || 0;
    amount.textContent = "$" + agreedAmount.toFixed(2);
    if (label) label.textContent = "Agreed provider booking amount";
    if (detail) detail.textContent = confirmedBooking.date || "";
    if (splitNote) splitNote.hidden = true;
    var splitOption = checkout.querySelector('input[name="payment-option"][value="split"]'); if (splitOption) { splitOption.disabled = true; var splitLabel = splitOption.closest("label"); if (splitLabel) splitLabel.hidden = true; }
    var fullOption = checkout.querySelector('input[name="payment-option"][value="full"]'); if (fullOption) fullOption.checked = true;
    var fullCopy = fullOption && fullOption.closest("label") && fullOption.closest("label").querySelector(".pay-option__copy"), fullTitle = fullCopy && fullCopy.querySelector(".pay-option__title"), fullText = fullCopy && fullCopy.querySelector(".pay-option__text");
    if (fullTitle) fullTitle.textContent = "Pay agreed provider price";
    if (fullText) fullText.textContent = "One confirmed supplier experience booking.";
    if (continueButton) continueButton.textContent = "Record payment preview";
    var cardFields = checkout.querySelector(".checkout__form"); if (cardFields) cardFields.hidden = true;
    var heading = checkout.querySelector("#checkout-title"), intro = checkout.querySelector(".checkout__head .modal__text");
    if (heading) heading.textContent = "Review your confirmed experience";
    if (intro) intro.textContent = "Review the experience, scheduled date, and amount agreed with your supplier.";
    var row = checkout.querySelector("[data-supplier-booking-summary]");
    if (!row) { row = document.createElement("div"); row.className = "checkout__summary-row checkout__summary-row--supplier"; row.dataset.supplierBookingSummary = "true"; checkout.querySelector(".checkout__summary").appendChild(row); }
    row.replaceChildren(); var name = document.createElement("span"), price = document.createElement("strong"); name.textContent = (confirmedBooking.serviceTitle || "Experience") + " · " + (confirmedBooking.supplierName || "Provider"); price.textContent = "$" + agreedAmount.toFixed(2); row.append(name, price);
    return;
  }
  var splitOption = checkout.querySelector('input[name="payment-option"][value="split"]'); if (splitOption) { splitOption.disabled = false; var splitLabel = splitOption.closest("label"); if (splitLabel) splitLabel.hidden = false; }
  var fullOption = checkout.querySelector('input[name="payment-option"][value="full"]'), fullCopy = fullOption && fullOption.closest("label") && fullOption.closest("label").querySelector(".pay-option__copy"), fullTitle = fullCopy && fullCopy.querySelector(".pay-option__title"), fullText = fullCopy && fullCopy.querySelector(".pay-option__text");
  if (fullTitle) fullTitle.textContent = "Pay in Full";
  if (fullText) fullText.textContent = "Pay the full trip total in one payment.";
  var defaultCardFields = checkout.querySelector(".checkout__form"); if (defaultCardFields) defaultCardFields.hidden = true;
  var supplierRow = checkout.querySelector("[data-supplier-booking-summary]"); if (supplierRow) supplierRow.remove();
  var defaultHeading = checkout.querySelector("#checkout-title"), defaultIntro = checkout.querySelector(".checkout__head .modal__text");
  if (defaultHeading) defaultHeading.textContent = "Choose how you’d like to pay";
  if (defaultIntro) defaultIntro.textContent = "Review your trip total, included essentials, and payment split.";
  amount.textContent = isSplit && perPerson ? perPerson.textContent.replace(/\s+per person$/i, "") : total.textContent;
  if (label) { label.textContent = isSplit ? "Your share due today" : "Amount due today"; }
  if (detail) { detail.textContent = isSplit ? "Equal share; all travelers have 48 hours to pay" : "One payment for the full trip"; }
  if (splitNote) { splitNote.hidden = !isSplit; }
  if (continueButton) { continueButton.textContent = "Pay " + amount.textContent; }
}

function initPlannerPayment() {
  var checkout = document.getElementById("checkout");
  if (!checkout) { return; }
  checkout.querySelectorAll('input[name="payment-option"]').forEach(function (option) {
    option.addEventListener("change", function () {
      var status = checkout.querySelector("[data-payment-status]");
      if (status) status.hidden = true;
      updatePaymentSummary();
    });
  });
  var continueButton = checkout.querySelector("[data-payment-continue]");
  if (continueButton) {
    continueButton.addEventListener("click", function () {
      var bookingIdForCheckout = new URLSearchParams(window.location.search).get("bookingId");
      if (bookingIdForCheckout && window.RoamlyPlatform && !RoamlyPlatform.paySupplierBooking(bookingIdForCheckout)) {
        var feedback=checkout.querySelector('[data-payment-status]');if(feedback){feedback.textContent="This booking is not ready for full payment. Check your request or group payment receipt.";feedback.hidden=false;}return;
      }
      var selected = checkout.querySelector('input[name="payment-option"]:checked');
      prepareTripConfirmation(selected ? selected.value : "full");
      var paymentParams = new URLSearchParams(); paymentParams.set("payment", selected ? selected.value : "full");
      var bookingId = new URLSearchParams(window.location.search).get("bookingId"); if (bookingId) paymentParams.set("bookingId", bookingId);
      window.location.href = "trip.html?" + paymentParams.toString();
    });
    checkout.addEventListener("submit", function (event) {
      event.preventDefault();
      continueButton.click();
    });
  }
  var sandboxCardFields=checkout.querySelector(".checkout__form");if(sandboxCardFields){sandboxCardFields.hidden=true;sandboxCardFields.querySelectorAll("input").forEach(function(field){field.disabled=true;});}
  updatePaymentSummary();
}

function prepareTripConfirmation(paymentType) {
  var form = document.querySelector("[data-planner-form]");
  var email = (sessionStorage.getItem("roamlySignedInEmail") || localStorage.getItem("roamlySignedInEmail") || "").trim().toLowerCase();
  var profile = {};
  var accounts = [];
  try { profile = JSON.parse(localStorage.getItem("roamlyUserProfile:" + email) || "{}"); } catch (error) {}
  try { accounts = JSON.parse(localStorage.getItem("roamlyLocalAccounts") || "[]"); } catch (error) {}
  var account = accounts.find(function (item) { return item.email === email; });
  var travelerCount = form ? Math.max(1, Math.min(20, parseInt(form.elements.travelers.value, 10) || 1)) : 1;
  var durationText = form ? form.elements.duration.value : "6 Days Full Experience";
  var durationMatch = durationText.match(/(\d+)/);
  var durationDays = durationMatch ? parseInt(durationMatch[1], 10) : 6;
  var startValue = form ? form.elements.travelDate.value : "";
  var endValue = "";
  if (startValue) {
    var start = new Date(startValue + "T12:00:00");
    var end = new Date(start);
    end.setDate(end.getDate() + durationDays - 1);
    endValue = end.getFullYear() + "-" + String(end.getMonth() + 1).padStart(2, "0") + "-" + String(end.getDate()).padStart(2, "0");
  }
  var total = document.querySelector('.quote-total [data-quote="total"]');
  var amount = document.querySelector("[data-payment-amount]");
  var trip = {
    reference: "RMLY-" + Math.random().toString(36).slice(2, 7).toUpperCase(),
    passengerName: profile.fullName || (account && account.name) || (email.endsWith("@roamly.com") ? "Nada Alawneh" : (email ? email.split("@")[0] : "Traveler")),
    email: email,
    origin: form ? form.elements.origin.value.trim() : "Amman, Jordan",
    destination: form ? form.elements.destination.value.trim() : "Your destination",
    travelers: travelerCount,
    startDate: startValue,
    endDate: endValue,
    duration: durationDays,
    travelStyle: form ? form.elements.style.value : "",
    budget: form ? form.elements.budget.value : "",
    total: total ? total.textContent.trim() : "",
    dueNow: amount ? amount.textContent.trim() : "",
    payment: paymentType,
    createdAt: new Date().toISOString()
  };
  var bookingId = new URLSearchParams(window.location.search).get("bookingId");
  if (bookingId) {
    try { var supplierBooking = JSON.parse(localStorage.getItem("roamly-market-requests") || "[]").find(function (request) { return request.id === bookingId && request.travelerConfirmedAt; }); if (supplierBooking) trip.supplierBooking = { id: supplierBooking.id, supplierName: supplierBooking.supplierName, serviceTitle: supplierBooking.serviceTitle, agreedPrice: Number(supplierBooking.agreedPrice) || 0, confirmedAt: supplierBooking.travelerConfirmedAt }; } catch (error) {}
  }
  sessionStorage.setItem("roamlyTripConfirmation", JSON.stringify(trip));
}

function initTripConfirmation() {
  const card = document.querySelector(".trip-card");
  const platform = window.RoamlyPlatform;
  if (!card || !platform) return;

  const params = new URLSearchParams(location.search);
  const group = params.get("group");
  const bookingId = params.get("bookingId");
  const email = platform.email();
  const bookings = platform.read("roamly-market-requests", []).filter((row) =>
    email && (row.travelerEmail === email || row.packagePayment?.recipientEmails?.includes(email)) &&
    (group ? row.bookingGroupId === group : bookingId && row.id === bookingId)
  );
  const title = card.querySelector("#trip-title");
  const summary = card.querySelector("[data-trip-summary]");
  const next = card.querySelector("[data-trip-next]");
  if (!bookings.length) {
    if (!group && !bookingId && params.has("payment")) {
      title.textContent = "Trip estimate saved";
      summary.textContent = "Your itinerary is available in the planner.";
    }
    return;
  }

  const booking = bookings[0];
  const packagePayment = booking.packagePayment;
  const paid = bookings.every((row) => row.payment?.status === "Paid (demo)");
  const amount = packagePayment?.totalCents ??
    bookings.reduce((total, row) => total + (row.financials?.grossCents || 0), 0);
  const format = new Intl.NumberFormat(document.documentElement.lang || "en", {
    style: "currency", currency: "USD"
  });

  title.textContent = paid ? "Paid in full" : "Payment incomplete";
  const total = document.createElement("strong");
  total.textContent = format.format(amount / 100);
  const description = document.createElement("span");
  description.textContent = paid ? "Payment preview recorded" : "Booking total";
  summary.append(total, document.createElement("br"), description);
  if (group) {
    next.href = "payment.html?group=" + encodeURIComponent(group);
    next.textContent = "View receipt";
  } else {
    next.href = "profile.html";
    next.textContent = "View profile";
  }

  if (!packagePayment) {
  const experiences = document.createElement("section");
  experiences.className = "trip-confirmed-experiences";
  const heading = document.createElement("h3");
  heading.textContent = "Selected supplier experiences";
  const list = document.createElement("ul");
  bookings.forEach((row) => {
    const item = document.createElement("li");
    const details = document.createElement("strong");
    details.textContent = [row.serviceTitle, row.supplierName, row.date].filter(Boolean).join(" · ");
    const status = document.createElement("span");
    status.textContent = row.status === "Pending" ? "Awaiting supplier confirmation" : (row.status || "");
    item.append(details, document.createElement("br"), status);
    list.append(item);
  });
  experiences.append(heading, list);
  next.parentElement.before(experiences);
  }

  const itinerary = booking.tripContext?.itinerary;
  if (!paid || !packagePayment || !itinerary?.origin || !itinerary.destination) return;

  const dialog = document.getElementById("boarding-passes");
  const openPass = card.querySelector("[data-boarding-passes-open]");
  dialog.querySelector("[data-pass-origin]").textContent = itinerary.origin;
  dialog.querySelector("[data-pass-destination]").textContent = itinerary.destination;

  dialog.querySelector("[data-pass-date]").textContent = itinerary.date || "";
  dialog.querySelector("[data-pass-count]").textContent = booking.travelers || "";
  const style = dialog.querySelector("[data-pass-style]");
  style.textContent = itinerary.style || itinerary.providerStyle || "";
  style.parentElement.hidden = !style.textContent;

  dialog.querySelector("[data-pass-total]").textContent = format.format(amount / 100);
  const passList = dialog.querySelector("[data-boarding-pass-list]");
  const template = passList.firstElementChild;
  const names = packagePayment.passengers || Array.from({ length: Number(booking.travelers) || 1 }, (_, index) =>
    index === 0 ? booking.travelerName : packagePayment.recipientEmails?.[index] || (document.documentElement.lang === "ar" ? "المسافر " : "Traveler ") + (index + 1));
  passList.replaceChildren(...names.map((name, index) => {
    const pass = template.cloneNode(true);
    pass.querySelector("[data-pass-traveler]").textContent = name;
    pass.querySelector("[data-pass-reference]").textContent = (group || booking.id).slice(-8).toUpperCase() + "-" + (index + 1);
    return pass;
  }));
  openPass.hidden = false;
  openPass.addEventListener("click", () => dialog.showModal());
  if (params.get("boarding") === "1") dialog.showModal();
}

function prefillPlannerFromQuery(form) {
  var params = new URLSearchParams(window.location.search);
  var destination = params.get("destination");
  var travelers = params.get("travelers");
  var budget = params.get("budget");
  var style = params.get("style");
  var duration = params.get("duration");
  var travelDate = params.get("travelDate");
  var origin = params.get("origin");
  var experienceType = params.get("serviceType");
  var providerStyle = params.get("providerStyle");
  var supplierId = params.get("supplierId");
  var tripNotes = params.get("tripNotes");
  var tripPace = params.get("tripPace"), activityLevel = params.get("activityLevel");
  var vibe = params.get("vibe");
  var range = params.get("range");
  var travelDefaults = readRoamlySettings(getRoamlyItineraryEmail());
  if (travelDefaults.rememberDefaults) {
    if (!travelers) travelers = String(travelDefaults.travelers || "");
    if (!budget) budget = travelDefaults.budget || "";
    if (!style) style = travelDefaults.style || "";
  }
  var destinationField = form.elements.namedItem("destination");
  var originField = form.elements.namedItem("origin");
  var travelersField = form.elements.namedItem("travelers");

  if (destination && destinationField) destinationField.value = destination;
  if (origin && originField) originField.value = origin;
  if (travelers && travelersField && Number(travelers) >= 1 && Number(travelers) <= 20) {
    travelersField.value = String(parseInt(travelers, 10));
  }

  var durationField = form.elements.namedItem("duration");
  if (duration && durationField && Array.from(durationField.options).some(function (option) { return option.value.toLowerCase() === duration.toLowerCase(); })) {
    durationField.value = duration;
  }
  var travelDateField = form.elements.namedItem("travelDate");
  if (travelDate && travelDateField && /^\d{4}-\d{2}-\d{2}$/.test(travelDate)) travelDateField.value = travelDate;
  var experienceTypeField = form.elements.namedItem("experienceType");
  if (experienceType && experienceTypeField) {
    if (Array.from(experienceTypeField.options).some(function (option) { return option.value.toLowerCase() === experienceType.toLowerCase(); })) experienceTypeField.value = experienceType;
    else form.dataset.requestedExperienceType = experienceType;
  }
  var providerStyleField = form.elements.namedItem("providerStyle");
  if (providerStyle && providerStyleField && (!providerStyleField.options || Array.from(providerStyleField.options).some(function (option) { return option.value.toLowerCase() === providerStyle.toLowerCase(); }))) providerStyleField.value = providerStyle;
  var supplierIdField = form.elements.namedItem("supplierId");
  if (supplierId && supplierIdField) supplierIdField.value = supplierId;
  var tripNotesField = form.elements.namedItem("tripNotes");
  if (tripNotes && tripNotesField) tripNotesField.value = tripNotes;
  for (const [name, value] of [["tripPace", tripPace], ["activityLevel", activityLevel]]) {
    if (value && form.elements[name]) form.elements[name].value = value;
  }

  if (!budget && range) {
    if (/under\s*\$?500/i.test(range)) budget = "Budget";
    else if (/1,000\s*-\s*2,500|2,500\+/i.test(range)) budget = "Luxury";
    else budget = "Balanced";
  }
  var budgetField = form.elements.namedItem("budget");
  if (budget && budgetField && Array.from(budgetField.options).some(function (option) { return option.value.toLowerCase() === budget.toLowerCase(); })) {
    budgetField.value = budget;
  }

  if (!style && vibe) {
    if (/honeymoon|relax/i.test(vibe)) style = "Relax & Beach";
    else if (/family|adventure|outdoors/i.test(vibe)) style = "Adventure & Outdoors";
    else if (/culture|food/i.test(vibe)) style = "Culture & Food";
  }
  var styleField = form.elements.namedItem("style");
  if (window.RoamlyTripStyles) style = RoamlyTripStyles.resolve(providerStyle) || RoamlyTripStyles.resolve(style);
  if (style && styleField && styleField.options && Array.from(styleField.options).some(function (option) { return !option.disabled && option.value.toLowerCase() === style.toLowerCase(); })) {
    styleField.value = style;
  }
  ["vibe", "companions", "priority"].forEach(function (name) {
    var field = form.elements.namedItem(name), value = params.get(name);
    if (field && value !== null && (!field.options || Array.from(field.options).some(function (option) { return option.value === value; }))) field.value = value;
  });
  if (params.has("interests") && form.elements.interests) form.elements.interests.value = params.get("interests");
}

function initDestinationAutocomplete(inputId, listId, toggleId, scoped) {
  var input = document.getElementById(inputId || "destinationSearch");
  var list = document.getElementById(listId || "destinationSuggestions");
  var toggle = document.getElementById(toggleId || "destinationToggle");
  if (input === null || list === null || toggle === null) return;

  var countries = "Afghanistan|Albania|Algeria|Andorra|Angola|Antigua and Barbuda|Argentina|Armenia|Australia|Austria|Azerbaijan|Bahamas|Bahrain|Bangladesh|Barbados|Belarus|Belgium|Belize|Benin|Bhutan|Bolivia|Bosnia and Herzegovina|Botswana|Brazil|Brunei|Bulgaria|Burkina Faso|Burundi|Cambodia|Cameroon|Canada|Cape Verde|Central African Republic|Chad|Chile|China|Colombia|Comoros|Congo|Costa Rica|Croatia|Cuba|Cyprus|Czechia|Denmark|Djibouti|Dominica|Dominican Republic|Ecuador|Egypt|El Salvador|Equatorial Guinea|Eritrea|Estonia|Eswatini|Ethiopia|Fiji|Finland|France|Gabon|Gambia|Georgia|Germany|Ghana|Greece|Grenada|Guatemala|Guinea|Guinea-Bissau|Guyana|Haiti|Honduras|Hungary|Iceland|India|Indonesia|Iran|Iraq|Ireland|Israel|Italy|Jamaica|Japan|Jordan|Kazakhstan|Kenya|Kiribati|Kuwait|Kyrgyzstan|Laos|Latvia|Lebanon|Lesotho|Liberia|Libya|Liechtenstein|Lithuania|Luxembourg|Madagascar|Malawi|Malaysia|Maldives|Mali|Malta|Marshall Islands|Mauritania|Mauritius|Mexico|Micronesia|Moldova|Monaco|Mongolia|Montenegro|Morocco|Mozambique|Myanmar|Namibia|Nauru|Nepal|Netherlands|New Zealand|Nicaragua|Niger|Nigeria|North Korea|North Macedonia|Norway|Oman|Pakistan|Palau|Palestine|Panama|Papua New Guinea|Paraguay|Peru|Philippines|Poland|Portugal|Qatar|Romania|Russia|Rwanda|Saint Kitts and Nevis|Saint Lucia|Saint Vincent and the Grenadines|Samoa|San Marino|Sao Tome and Principe|Saudi Arabia|Senegal|Serbia|Seychelles|Sierra Leone|Singapore|Slovakia|Slovenia|Solomon Islands|Somalia|South Africa|South Korea|South Sudan|Spain|Sri Lanka|Sudan|Suriname|Sweden|Switzerland|Syria|Taiwan|Tajikistan|Tanzania|Thailand|Timor-Leste|Togo|Tonga|Trinidad and Tobago|Tunisia|Turkey|Turkmenistan|Tuvalu|Uganda|Ukraine|United Arab Emirates|United Kingdom|United States|Uruguay|Uzbekistan|Vanuatu|Vatican City|Venezuela|Vietnam|Yemen|Zambia|Zimbabwe".split("|").map(function (name) {
    return { name: name, type: "Country" };
  });
  var cities = [
    "Amman, Jordan", "Aqaba, Jordan", "Abu Dhabi, United Arab Emirates", "Dubai, United Arab Emirates",
    "Istanbul, Turkey", "Cappadocia, Turkey", "Antalya, Turkey", "Izmir, Turkey", "Ankara, Turkey", "Bursa, Turkey",
    "Paris, France", "Nice, France", "Lyon, France", "Rome, Italy", "Venice, Italy", "Florence, Italy",
    "London, United Kingdom", "Edinburgh, United Kingdom", "New York, United States", "Los Angeles, United States",
    "Toronto, Canada", "Vancouver, Canada", "Tokyo, Japan", "Kyoto, Japan", "Seoul, South Korea",
    "Bangkok, Thailand", "Phuket, Thailand", "Bali, Indonesia", "Ubud, Indonesia", "Jakarta, Indonesia", "Singapore", "Kuala Lumpur, Malaysia",
    "Athens, Greece", "Santorini, Greece", "Barcelona, Spain", "Madrid, Spain", "Lisbon, Portugal",
    "Cairo, Egypt", "Marrakech, Morocco", "Cape Town, South Africa", "Sydney, Australia", "Reykjavik, Iceland",
    "Doha, Qatar", "Muscat, Oman", "Beirut, Lebanon", "Riyadh, Saudi Arabia"
  ].map(function (name) {
    return { name: name, type: "Popular city" };
  });
  var destinations = countries.concat(cities);
  var jordanOnly = input.hasAttribute("data-jordan-only") || scoped?.primary.hasAttribute("data-jordan-only");
  if (jordanOnly && window.RoamlyJordanLocations) {
    cities = [...new Map(window.RoamlyJordanLocations.flatMap(([, , locations]) => locations).map(([name, ar]) => [name,{name:name + ", Jordan",arabic:ar,type:"Jordan"}])).values()];
    destinations = scoped ? cities : [{name:"Jordan",arabic:"الأردن",type:"Country"},...cities];
  }
  var popular = ["Amman, Jordan", "Dubai, United Arab Emirates", "Istanbul, Turkey", "Paris, France", "Rome, Italy", "Tokyo, Japan", "Bali, Indonesia", "Maldives"];
  if (jordanOnly) popular = ["Amman, Jordan","As-Salt, Jordan","Ajloun, Jordan","Jerash, Jordan","Petra, Jordan","Wadi Rum, Jordan","Aqaba, Jordan"];
  var activeIndex = -1;
  var optionId = 0;
  var lookupTimer;
  var lookupController;
  var box = input.closest(".destination-combobox");
  var regionNames = scoped ? new Intl.DisplayNames(["en"], { type: "region", fallback: "none" }) : null;
  var arabicRegionNames = scoped ? new Intl.DisplayNames(["ar"], { type: "region", fallback: "none" }) : null;
  var countryCodes = new Map();

  function normalize(value) {
    return value.toLocaleLowerCase().normalize("NFD").replace(/[\u0300-\u036f]/g, "");
  }

  function countryScope() {
    var parts = scoped.primary.value.trim().split(/[,،]/).map(function (part) { return part.trim(); });
    var city = cities.find(function (item) { return normalize(item.name.split(",")[0]) === normalize(parts[0]); });
    var name = parts.length > 1 ? parts.at(-1) : city?.name.split(", ").at(-1) || parts[0];
    var aliases = { turkey: "TR", türkiye: "TR", uae: "AE", uk: "GB", usa: "US", "تركيا": "TR" };
    if (!countryCodes.size) {
      for (var a = 65; a <= 90; a++) for (var b = 65; b <= 90; b++) {
        var code = String.fromCharCode(a, b);
        for (var names of [regionNames, arabicRegionNames]) {
          var region = names.of(code);
          if (region) countryCodes.set(normalize(region), code);
        }
      }
    }
    var code = Object.hasOwn(aliases, normalize(name)) ? aliases[normalize(name)] : countryCodes.get(normalize(name));
    var catalogName = countries.find(function (item) {
      return normalize(item.name) === normalize(name) || (code && countryCodes.get(normalize(item.name)) === code);
    });
    return { name: catalogName?.name || (code === "TR" ? "Turkey" : code ? regionNames.of(code) : ""), code: code };
  }

  function closeList() {
    clearTimeout(lookupTimer);
    lookupController?.abort();
    list.hidden = true;
    input.setAttribute("aria-expanded", "false");
    toggle.setAttribute("aria-expanded", "false");
    input.removeAttribute("aria-activedescendant");
    activeIndex = -1;
  }

  function renderOptions(query) {
    clearTimeout(lookupTimer);
    lookupController?.abort();
    list.textContent = "";
    activeIndex = -1;
    optionId += 1;

    var normalizedQuery = normalize(query.trim());
    var scope = scoped ? countryScope() : null;
    var matches = scope ? cities.filter(function (item) {
      return item.name.endsWith(", " + scope.name) && normalize(item.name) !== normalize(scoped.primary.value.trim()) &&
        (!normalizedQuery || normalize(item.name).includes(normalizedQuery) || normalize(item.arabic || "").includes(normalizedQuery));
    }).slice(0, 9) : normalizedQuery
      ? destinations.filter(function (destination) { return normalize(destination.name).includes(normalizedQuery) || normalize(destination.arabic || "").includes(normalizedQuery); }).slice(0, 9)
      : popular.map(function (name) { return destinations.find(function (destination) { return destination.name === name; }); }).filter(Boolean);

    var heading = document.createElement("div");
    heading.className = "destination-suggestions__heading";
    heading.setAttribute("role", "presentation");
    var arabic = document.documentElement.lang === "ar";
    heading.textContent = scope ? (arabic ? "أماكن ضمن " : "Places in ") +
      (scope.code ? (arabic ? arabicRegionNames.of(scope.code) : scope.name) : (arabic ? "البلد المختار" : "the selected country")) :
      normalizedQuery ? "Matching destinations" : "Popular destinations";
    list.appendChild(heading);

    function addOptions(results) {
      list.querySelector(".destination-suggestions__empty")?.remove();
      results.forEach(function (destination) {
        var option = document.createElement("div");
        option.className = "destination-suggestion";
        option.id = list.id + "-option-" + optionId + "-" + list.children.length;
        option.setAttribute("role", "option");
        option.setAttribute("aria-selected", "false");
        option.dataset.value = destination.name;
        var name = document.createElement("span");
        name.className = "destination-suggestion__name";
        name.textContent = destination.name;
        var type = document.createElement("span");
        type.className = "destination-suggestion__type";
        type.textContent = scope ? (arabic ? "مكان" : "Place") : destination.type;
        option.append(name, type);
        list.append(option);
      });
    }
    if (matches.length) addOptions(matches);
    else {
      var empty = document.createElement("div");
      empty.className = "destination-suggestions__empty";
      empty.setAttribute("role", "presentation");
      empty.textContent = !scope ? "No match yet - keep typing or enter your own destination." :
        !scope.code ? (arabic ? "اختاري بلد أو وجهة بصيغة مدينة، بلد بالأعلى." : "Choose a country or enter a city and country above.") :
        (arabic ? "اكتبي اسم مدينة أو مكان للبحث داخل البلد." : "Type a city or place to search within this country.");
      list.appendChild(empty);
    }
    var term = query.split(/[,،]/)[0].trim();
    if (!jordanOnly && scope?.code && term.length >= 2 && matches.length < 9) {
      lookupTimer = setTimeout(async function () {
        var controller = new AbortController();
        lookupController = controller;
        var params = new URLSearchParams({ name: term, countryCode: scope.code, count: "9", language: "en" });
        try {
          var reply = await fetch("https://geocoding-api.open-meteo.com/v1/search?" + params, { signal: controller.signal });
          if (!reply.ok) return;
          var places = (await reply.json()).results || [];
          if (controller.signal.aborted || list.hidden) return;
          var seen = new Set(matches.map(function (item) { return normalize(item.name); }));
          seen.add(normalize(scoped.primary.value.trim()));
          var choices = [];
          for (var place of places) {
            if (place.country_code !== scope.code || !/^(PPL|ISL|ADM)/.test(place.feature_code || "")) continue;
            var name = place.name + ", " + scope.name;
            if (seen.has(normalize(name))) continue;
            seen.add(normalize(name));
            choices.push({ name: name });
          }
          if (choices.length) addOptions(choices.slice(0, 9 - matches.length));
        } catch {}
      }, 275);
    }
  }

  function openList(query) {
    renderOptions(query);
    list.hidden = false;
    input.setAttribute("aria-expanded", "true");
    toggle.setAttribute("aria-expanded", "true");
  }

  function chooseOption(option) {
    if (!option) return;
    input.value = option.getAttribute("data-value");
    if (scoped) {
      input.dataset.chosenDestination = input.value;
      input.setCustomValidity("");
    }
    input.dispatchEvent(new Event("change", { bubbles: true }));
    input.focus();
    closeList();
  }

  function setActive(index) {
    var options = list.querySelectorAll('[role="option"]');
    if (options.length === 0) return;
    activeIndex = Math.max(0, Math.min(index, options.length - 1));
    for (var i = 0; i < options.length; i++) {
      var isActive = i === activeIndex;
      options[i].setAttribute("aria-selected", isActive ? "true" : "false");
      if (isActive) {
        input.setAttribute("aria-activedescendant", options[i].id);
        options[i].scrollIntoView({ block: "nearest" });
      }
    }
  }

  input.addEventListener("focus", function () { openList(input.value); });
  input.addEventListener("input", function () {
    if (scoped) input.setCustomValidity("");
    openList(input.value);
  });
  toggle.addEventListener("click", function () {
    input.focus();
    openList(scoped && input.value === input.dataset.chosenDestination ? "" : input.value);
  });
  input.addEventListener("keydown", function (event) {
    if (event.key === "ArrowDown") {
      event.preventDefault();
      if (list.hidden) openList(input.value);
      setActive(activeIndex + 1);
    } else if (event.key === "ArrowUp" && !list.hidden) {
      event.preventDefault();
      setActive(activeIndex < 0 ? 0 : activeIndex - 1);
    } else if (event.key === "Enter" && !list.hidden && activeIndex >= 0) {
      event.preventDefault();
      chooseOption(list.querySelectorAll('[role="option"]')[activeIndex]);
    } else if (event.key === "Escape" && !list.hidden) {
      event.preventDefault();
      closeList();
    }
  });
  list.addEventListener("pointerdown", function (event) {
    var option = event.target.closest('[role="option"][data-value]');
    if (option !== null) {
      event.preventDefault();
      chooseOption(option);
    }
  });
  document.addEventListener("pointerdown", function (event) {
    if (!box.contains(event.target)) closeList();
  }, scoped ? { signal: scoped.signal } : undefined);
  box.addEventListener("focusout", function (event) {
    if (!box.contains(event.relatedTarget)) closeList();
  });
  scoped?.signal.addEventListener("abort", closeList, { once: true });
  if (scoped) return countryScope;
}

function initPlanner() {
  var form = document.querySelector("[data-planner-form]");
  var plan = document.querySelector("[data-plan]");
  if (form === null || plan === null) { return; }

  var personalJordan = form.hasAttribute("data-jordan-traveler");
  prefillPlannerFromQuery(form);

  function readPlannerUser() {
    return (sessionStorage.getItem("roamlySignedInEmail") || localStorage.getItem("roamlySignedInEmail") || "").trim().toLowerCase();
  }

  var generateButton = form.querySelector('button[type="submit"]');
  function setGenerateButtonLabel(label) {
    if (generateButton) generateButton.innerHTML = '<i class="fa-solid fa-wand-magic-sparkles" aria-hidden="true"></i> ' + label;
  }

  setGenerateButtonLabel(form.hasAttribute("data-jordan-traveler") ? "See my options" : "Compare matching offers");

  function readPlannerValues() {
    return {
      origin: form.elements.namedItem("origin").value,
      destination: form.elements.namedItem("destination").value,
      travelers: String(window.RoamlyJourney.partyCount()),
      duration: form.elements.namedItem("duration").value,
      travelDate: form.elements.namedItem("travelDate").value,
      budget: form.elements.namedItem("budget").value,
      style: form.elements.namedItem("style").value,
      providerStyle: form.elements.namedItem("providerStyle").value,
      supplierId: form.elements.namedItem("supplierId").value,
      experienceType: form.elements.namedItem("experienceType").value,
      activityTypes: Object.fromEntries(Array.from(activityFields)
        .filter(function ([style, field]) { return field.value && window.RoamlyJourney.selectedStyles().includes(style); })
        .map(function ([style, field]) { return [style, field.value]; })),
      tripPace: form.elements.namedItem("tripPace").value,
      activityLevel: form.elements.namedItem("activityLevel").value,
      tripNotes: form.elements.namedItem("tripNotes").value.trim(),
      vibe: form.elements.namedItem("vibe").value,
      companions: form.elements.namedItem("companions").value,
      priority: form.elements.namedItem("priority").value,
      interests: form.elements.interests.value,
      ...window.RoamlyJourney.values()
    };
  }

  var generatedTrip = "";
  function itinerarySignature(values) {
    return JSON.stringify(["origin", "destination", "travelers", "duration", "travelDate", "budget",
      "style", "tripPace", "activityLevel", "tripNotes", "vibe", "companions", "priority", "interests", "stops", "stays", "rides", "styles", "preferences"]
      .map(function (key) { return values[key]; }));
  }

  function restorePendingPlanner() {
    var params = new URLSearchParams(window.location.search);
    if (params.get("resume") !== "1") return false;

    var pending = null;
    try { pending = JSON.parse(sessionStorage.getItem("roamlyPendingPlanner") || "null"); } catch (error) {}
    sessionStorage.removeItem("roamlyPendingPlanner");
    if (!pending) return false;

    ["origin", "destination", "travelers", "duration", "travelDate", "budget", "style", "providerStyle", "supplierId", "experienceType", "tripPace", "activityLevel", "tripNotes", "vibe", "companions", "priority"].forEach(function (name) {
      var field = form.elements.namedItem(name);
      if (field && pending[name] !== undefined) {
        if (name === "style") field.value = window.RoamlyTripStyles.resolve(pending[name]) || field.value;
        else if (name === "experienceType" && !Array.from(field.options).some(function (option) { return option.value === pending[name]; })) form.dataset.requestedExperienceType = pending[name];
        else field.value = pending[name];
      }
    });
    if (typeof pending.interests === "string") form.elements.interests.value = pending.interests;
    window.RoamlyJourney.restore(pending);
    syncActivityTypes(pending.activityTypes);
    return true;
  }

  var dateField = form.elements.namedItem("travelDate");
  function toLocalIsoDate(date) {
    return date.getFullYear() + "-" + String(date.getMonth() + 1).padStart(2, "0") + "-" + String(date.getDate()).padStart(2, "0");
  }
  function shiftIsoDate(isoDate, days) {
    var date = new Date(isoDate + "T12:00:00");
    date.setDate(date.getDate() + days);
    return toLocalIsoDate(date);
  }
  if (dateField && !dateField.value) dateField.value = toLocalIsoDate(new Date());
  if (dateField) dateField.min = toLocalIsoDate(new Date());

  var providerActivityField = form.elements.namedItem("experienceType");
  var activityFields = new Map([["Adventure & Nature", providerActivityField]]);
  var activityGrid = providerActivityField.closest(".planner-fields");
  var plannerStyle = form.elements.namedItem("style");
  var tripStyles = window.RoamlyTripStyles;
  function syncActivityTypes(restored) {
    if (personalJordan) {
      form.elements.providerStyle.value = plannerStyle.value;
      return;
    }
    if (!plannerStyle.selectedOptions.length || plannerStyle.selectedOptions[0].disabled) {
      plannerStyle.value = Array.from(plannerStyle.options).find(function (option) { return !option.disabled; }).value;
    }
    form.elements.providerStyle.value = plannerStyle.value;
    var catalog = window.RoamlySupplierServices;
    var commerce = window.RoamlyCommerce;
    var services = commerce ? commerce.services() : RoamlyPlatform.read("roamly-market-services", []);
    var accounts = new Map(RoamlyPlatform.read("roamlyLocalAccounts", []).map(function (account) { return [account.id, account]; }));
    var values = readPlannerValues();
    services = services.filter(function (service) {
      return service && RoamlyPlatform.isPlannerSupplierOffer(service, accounts.get(service.supplierId)) &&
        commerce && window.RoamlyJourney.matchesOfferTrip(service, values) &&
        (!values.supplierId || service.supplierId === values.supplierId);
    });
    var chosen = window.RoamlyJourney.selectedStyles();
    var adventure = "Adventure & Nature";
    var selected = restored?.[adventure] ?? form.dataset.requestedExperienceType ?? providerActivityField.value;
    var noOffers = document.documentElement.lang === "ar" ? "ما في عروض بتناسب محطاتك وعدد المسافرين" : "No offers fit your stops and group size";
    providerActivityField.replaceChildren(new Option("Any matching activity", ""));
    var adventureSelected = chosen.includes(adventure);
    providerActivityField.closest("label").hidden = !adventureSelected;
    if (adventureSelected) {
      var publishedTypes = new Set(services.filter(function (service) {
        return tripStyles.supplierMatches(service, adventure, accounts);
      }).map(tripStyles.activityType).filter(Boolean));
      catalog.categories.forEach(function (category) {
        var group = document.createElement("optgroup");
        group.label = window.RoamlyI18n ? RoamlyI18n.translate(category.name) : category.name;
        catalog.serviceTypes[category.id].forEach(function (type) {
          if (publishedTypes.delete(type)) group.append(new Option(type, type));
        });
        if (group.children.length) providerActivityField.append(group);
      });
      publishedTypes.forEach(function (type) { providerActivityField.append(new Option(type, type)); });
    }
    if (providerActivityField.options.length === 1) providerActivityField.options[0].textContent = noOffers;
    providerActivityField.disabled = providerActivityField.options.length === 1;
    var normalized = catalog.normalizeType(selected);
    providerActivityField.value = Array.from(providerActivityField.options).some(function (option) {
      return option.value === normalized;
    }) ? normalized : "";
    delete form.dataset.requestedExperienceType;
    Object.keys(tripStyles.styles).forEach(function (style) {
      if (style === adventure) return;
      var field = activityFields.get(style);
      if (!chosen.includes(style)) {
        if (field) {
          field.closest("label").remove();
          activityFields.delete(style);
        }
        return;
      }
      if (!field) {
        var label = document.createElement("label");
        label.className = "field";
        var heading = document.createElement("span");
        heading.className = "field__label";
        heading.textContent = style;
        field = document.createElement("select");
        field.className = "input";
        field.dataset.activityStyle = style;
        label.append(heading, field);
        activityGrid.append(label);
        activityFields.set(style, field);
      }
      var previous = restored ? restored[style] || "" : field.value;
      var types = Array.from(new Set(services
        .filter(function (service) { return tripStyles.supplierMatches(service, style, accounts); })
        .map(tripStyles.activityType).filter(Boolean))).sort();
      field.replaceChildren(new Option(types.length ? "Any matching activity" : noOffers, ""), ...types.map(function (type) {
        return new Option(type, type);
      }));
      field.disabled = !types.length;
      field.value = types.includes(previous) ? previous : "";
    });
    if (window.RoamlyI18n) RoamlyI18n.apply();
  }
  function focusTripForm() {
    var destination = form.elements.destination;
    form.scrollIntoView({ block: "start" });
    destination.focus({ preventScroll: true });
  }
  form.elements.destination.addEventListener("input", function () {
    form.elements.supplierId.value = "";
  });
  plannerStyle.addEventListener("change", function () {
    form.elements.supplierId.value = "";
    syncActivityTypes();
  });
  form.addEventListener("roamly:interests", function () { syncActivityTypes(); });
  window.addEventListener("storage", function (event) {
    if (!event.key || ["roamly-market-services", "roamlyLocalAccounts", "roamlySubscriptionReceipts"].includes(event.key) ||
        event.key.startsWith("roamlyEntitlement:")) syncActivityTypes();
  });
  document.addEventListener("roamly:languagechange", function () { syncActivityTypes(); });
  document.addEventListener("DOMContentLoaded", function () { syncActivityTypes(); }, { once: true });
  syncActivityTypes();
  var shouldResumeGeneration = restorePendingPlanner();
  function getTravelersCount() {
    if (window.RoamlyJourney) return window.RoamlyJourney.partyCount();
    var inputField = form.elements.namedItem("travelers");
    if (!inputField) return 1;
    var num = parseInt(inputField.value, 10);
    if (isNaN(num) === true) { num = 1; }
    if (num < 1) { num = 1; }
    if (num > 20) { num = 20; }
    return num;
  }

  function showPlan() {
    plan.hidden = false;
    generatedTrip = itinerarySignature(readPlannerValues());
    setGenerateButtonLabel(form.hasAttribute("data-jordan-traveler") ? "See my options" : "Compare matching offers");
    var count = getTravelersCount();
    renderQuote(count);
    renderPlannerDays();
    setWeatherMode(false, true);
  }

  var dayList = plan.querySelector("[data-day-list]");
  var dayTemplates = [
    ["Historic Istanbul", ["Start in Sultanahmet", "Visit Hagia Sophia and the Blue Mosque", "Lunch near the historic square", "Walk the waterfront at sunset"]],
    ["Markets and the old city", ["Browse the Grand Bazaar", "Explore the Spice Bazaar", "Pause for Turkish coffee", "See the city from a Galata viewpoint"]],
    ["Galata and Karaköy", ["Walk Galata’s historic lanes", "Explore Karaköy’s waterfront", "Choose a local lunch spot", "Take an evening Bosphorus ferry"]],
    ["Palaces and the Bosphorus", ["Visit Dolmabahçe Palace", "Stroll along the Bosphorus", "Explore the Beşiktaş neighborhood", "Enjoy a relaxed dinner nearby"]],
    ["Across to the Asian side", ["Take the ferry to Kadıköy", "Explore the market streets", "Have lunch by the waterfront", "Watch sunset from Moda coast"]],
    ["A slower island day", ["Take a ferry to the Princes’ Islands", "Explore the island at your own pace", "Pause for a seaside lunch", "Return to the city in the afternoon"]],
    ["Colorful neighborhoods", ["Walk through Balat and Fener", "Visit neighborhood landmarks", "Try a local café", "Take an easy Golden Horn stroll"]],
    ["Wellness and free time", ["Enjoy a traditional hammam", "Keep the afternoon open", "Browse a neighborhood you loved", "Choose dinner close to your stay"]],
    ["Food and favorite finds", ["Visit a local food market", "Join a tasting or cooking session", "Revisit a favorite district", "Enjoy a final evening by the water"]],
    ["A gentle farewell", ["Have a relaxed breakfast", "Pick up last-minute souvenirs", "Leave time for your transfer", "Depart with a little room to spare"]]
  ];
  var generalDayTitles = ["Arrival and orientation", "Landmarks and local culture", "Neighborhoods at your pace", "A day for local flavors", "Scenic highlights", "A little time to unwind", "Local discoveries", "An easy day out", "Your favorite finds", "A gentle farewell"];
  var rainIdeasByDay = [
    ["Start at a covered café near the old city", "Explore an indoor museum or landmark", "Take a longer lunch close by", "Wind down over tea in a sheltered spot"],
    ["Browse a covered market at an easy pace", "Try an indoor food hall or tasting", "Pause for Turkish coffee", "Visit a gallery or cultural space"],
    ["Choose a neighborhood gallery", "Settle into a covered café", "Keep lunch close to your next stop", "Explore a bookshop or local design store"],
    ["Spend more time inside a palace or museum", "Take a relaxed café break", "Choose a nearby indoor lunch", "Enjoy a hammam or wellness stop"],
    ["Visit an indoor cultural landmark", "Explore a covered market", "Have lunch somewhere sheltered", "Choose a cozy café for the evening"],
    ["Plan a slow breakfast indoors", "Book a hammam or spa visit", "Try a local cooking or tasting session", "Keep the evening close to your stay"],
    ["Explore an indoor exhibit", "Visit a craft or design workshop", "Take a warm café break", "Choose a covered dinner spot"],
    ["Leave the morning flexible", "Pick a museum or indoor attraction", "Enjoy a long local lunch", "Browse a covered market"],
    ["Return to a favorite indoor stop", "Shop in a covered arcade", "Take a final coffee break", "Choose a relaxed indoor dinner"],
    ["Have breakfast near your stay", "Pick up essentials from a covered shop", "Keep time open for your transfer", "Set out with weather-ready layers"]
  ];
  var generalRainIdeasByDay = [
    ["Start at a covered café near your stay", "Choose an indoor museum or landmark", "Take a longer lunch close by", "Wind down in a sheltered spot"],
    ["Browse a covered market", "Try an indoor food hall", "Pause for a warm drink", "Visit a gallery or cultural space"],
    ["Choose a neighborhood gallery", "Settle into a covered café", "Keep lunch close to your next stop", "Explore a local bookshop"],
    ["Spend more time inside a landmark", "Take a relaxed café break", "Choose a nearby indoor lunch", "Consider a wellness stop"],
    ["Visit an indoor cultural attraction", "Explore a covered market", "Have lunch somewhere sheltered", "Choose a cozy café for the evening"],
    ["Plan a slow breakfast indoors", "Book a spa or wellness visit", "Try a local cooking or tasting session", "Keep the evening close to your stay"],
    ["Explore an indoor exhibit", "Visit a craft or design workshop", "Take a warm café break", "Choose a covered dinner spot"],
    ["Leave the morning flexible", "Pick a museum or indoor attraction", "Enjoy a long local lunch", "Browse a covered arcade"],
    ["Return to a favorite indoor stop", "Shop in a covered arcade", "Take a final coffee break", "Choose a relaxed indoor dinner"],
    ["Have breakfast near your stay", "Pick up essentials from a covered shop", "Keep time open for your transfer", "Set out with weather-ready layers"]
  ];
  var weatherAdjustments = {};

  function renderPlannerDays() {
    if (!dayList) return;
    var values = readPlannerValues();
    var match = String(values.duration).match(/^(\d+)/);
    var dayCount = match ? Math.max(1, Math.min(10, Number(match[1]))) : 6;
    var destination = String(values.destination || "Somewhere new").trim() || "Somewhere new";
    var destinations = values.stops.map(function (stop) { return stop.destination; });
    var localize = function (value) { return window.RoamlyI18n?.translate(value) || value; };
    var arabic = window.RoamlyI18n?.language === "ar";
    var dayStateKey = JSON.stringify([values.travelDate, values.stops]);
    var openDays = new Set(dayList.dataset.route === dayStateKey
      ? Array.from(dayList.querySelectorAll(".day-card[open]"), function (day) { return day.id; })
      : []);
    dayList.dataset.route = dayStateKey;
    plan.querySelector("[data-plan-style]").textContent = values.styles.map(localize).join(" · ");
    document.querySelectorAll("[data-plan-title]").forEach(function (title) { title.textContent = destinations.join(" → "); });
    document.querySelectorAll("[data-plan-length]").forEach(function (length) { length.textContent = dayCount + (dayCount === 1 ? " day" : " days"); });
    dayList.replaceChildren();

    for (var dayIndex = 0; dayIndex < dayCount; dayIndex += 1) {
      var city = window.RoamlyJourney.stopForDay(values, dayIndex);
      var isIstanbul = /istanbul/i.test(city);
      var themedStops = tripStyles.styles[values.styles[dayIndex % values.styles.length]]?.stops;
      var template = dayTemplates[dayIndex];
      var displayDayTitle = isIstanbul && !themedStops ? template[0] : generalDayTitles[dayIndex];
      var dayCard = document.createElement("details");
      dayCard.className = "card day-card";
      dayCard.id = "planner-day-" + (dayIndex + 1);
      dayCard.open = openDays.has(dayCard.id);
      var heading = document.createElement("summary");
      heading.className = "day-card__head";
      var headingGroup = document.createElement("div");
      headingGroup.className = "day-card__heading";
      var chip = document.createElement("span");
      chip.className = "day-card__chip";
      chip.textContent = (arabic ? "اليوم " : "Day ") + (dayIndex + 1);
      var titleEl = document.createElement("span");
      titleEl.className = "day-card__title";
      titleEl.textContent = destinations.length > 1 ? city + " · " + localize(displayDayTitle) : displayDayTitle;
      headingGroup.append(chip, titleEl);
      heading.append(headingGroup);
      var tripDate = shiftIsoDate(values.travelDate || toLocalIsoDate(new Date()), dayIndex);
      var dateLabel = document.createElement("time");
      dateLabel.className = "day-card__date";
      dateLabel.dateTime = tripDate;
      dateLabel.textContent = new Intl.DateTimeFormat(arabic ? "ar-JO" : "en", { month: "short", day: "numeric" }).format(new Date(tripDate + "T12:00:00"));
      heading.append(dateLabel);
      var toggle = document.createElement("span");
      toggle.className = "day-card__toggle";
      toggle.innerHTML = '<span data-i18n="plannerShowDay">Show</span><span data-i18n="plannerHideDay">Hide</span><i class="fa-solid fa-chevron-down" aria-hidden="true"></i>';
      toggle.children[0].textContent = arabic ? "عرض" : "Show";
      toggle.children[1].textContent = arabic ? "إخفاء" : "Hide";
      heading.append(toggle);
      dayCard.append(heading);
      var dayBody = document.createElement("div");
      dayBody.className = "day-card__body";
      if (dayIndex > 0 && city !== window.RoamlyJourney.stopForDay(values, dayIndex - 1)) {
        var transfer = document.createElement("p");
        transfer.className = "planner-day-transfer";
        var routeLabel = window.RoamlyI18n?.language === "ar" ? "التنقّل إلى " : "Transfer to ";
        var mode = values.preferences.betweenStops;
        transfer.textContent = routeLabel + city + (mode ? " · " + window.RoamlyJourney.translate(mode) : "");
        dayBody.append(transfer);
      }
      var timeline = document.createElement("div");
      timeline.className = "timeline";
      var activities = themedStops ? [
        themedStops[dayIndex % themedStops.length][0],
        themedStops[(dayIndex + 1) % themedStops.length][0],
        themedStops[(dayIndex + 2) % themedStops.length][0],
        dayIndex === dayCount - 1 ? "Leave time for your transfer" : "Leave time for an easy evening"
      ] : template[1];
      activities.forEach(function (activity, activityIndex) {
        var item = document.createElement("article");
        item.className = "timeline__item";
        var time = document.createElement("time");
        time.className = "timeline__time";
        var relaxed = /unhurried|comfort/i.test(values.vibe) || /relaxed/i.test(values.tripPace);
        var activeVibe = /active/i.test(values.vibe) || /active/i.test(values.tripPace);
        time.textContent = (relaxed ? ["10:30 AM","01:00 PM","03:30 PM","06:00 PM"] : activeVibe ? ["08:30 AM","11:30 AM","02:30 PM","05:30 PM"] : ["09:30 AM", "12:30 PM", "03:30 PM", "06:00 PM"])[activityIndex];
        var detail = document.createElement("div");
        var activityTitle = document.createElement("div");
        activityTitle.className = "timeline__title";
        var activityText = document.createElement("span");
        var isRainy = Boolean(weatherAdjustments[dayIndex]);
        activityText.textContent = isRainy ? (isIstanbul ? rainIdeasByDay[dayIndex][activityIndex] : generalRainIdeasByDay[dayIndex][activityIndex]) : (isIstanbul || themedStops ? activity : ["Get oriented in a signature district", "Visit a landmark or cultural highlight", "Take a relaxed local food break", "Leave time for an easy evening"][activityIndex]);
        var wand = document.createElement("button");
        wand.type = "button";
        wand.className = "timeline__swap";
        wand.dataset.planChange = "true";
        wand.dataset.dayNumber = String(dayIndex + 1);
        wand.dataset.dayTitle = displayDayTitle + " · " + city;
        wand.dataset.activityTitle = activityText.textContent;
        wand.setAttribute("aria-label", "Request a change to " + activityText.textContent);
        wand.title = "Request a change to this stop";
        wand.innerHTML = '<i class="fa-solid fa-wand-magic-sparkles" aria-hidden="true"></i>';
        activityTitle.append(activityText, wand);
        var description = document.createElement("p");
        description.className = "timeline__text";
        description.textContent = isRainy ? "Rain mode: this idea favors an indoor or covered stop." : (isIstanbul ? "A flexible suggestion; confirm opening hours and availability before you go." : "A flexible planning idea to personalize with your travel desk.");
        if (!isRainy && activityIndex === 2 && /family/i.test(values.companions)) description.textContent = "Keep this stop short and leave time for family breaks.";
        if (!isRainy && /accessible/i.test(values.priority)) description.textContent = "Check step-free access and distances before choosing this stop.";
        detail.append(activityTitle, description);
        item.append(time, detail);
        timeline.append(item);
      });
      dayBody.append(timeline);
      dayCard.append(dayBody);
      dayList.append(dayCard);
    }
    window.dispatchEvent(new CustomEvent("roamly:planrendered",{detail:readPlannerValues()}));
  }

  var weatherButton = plan.querySelector("[data-weather-regenerate]");
  var weatherLabel = plan.querySelector("[data-weather-label]");
  var weatherValue = plan.querySelector("[data-weather-value]");
  var weatherFeedback = plan.querySelector("[data-weather-feedback]");
  var clothingTip = plan.querySelector("[data-weather-clothing]");
  var rainModeEnabled = false;

  function setWeatherMode(enabled, quiet) {
    rainModeEnabled = enabled;
    weatherAdjustments = {};
    var match = String(readPlannerValues().duration).match(/^(\d+)/);
    var dayCount = match ? Math.max(1, Math.min(10, Number(match[1]))) : 6;
    if (enabled) {
      for (var rainyDay = 0; rainyDay < dayCount; rainyDay += 1) weatherAdjustments[rainyDay] = true;
    }
    if (weatherButton) {
      weatherButton.setAttribute("aria-pressed", enabled ? "true" : "false");
      weatherButton.innerHTML = enabled
        ? '<i class="fa-solid fa-sun" aria-hidden="true"></i> Restore original ideas'
        : '<i class="fa-solid fa-cloud-rain" aria-hidden="true"></i> Show indoor alternatives';
    }
    if (weatherLabel) weatherLabel.textContent = enabled ? "Rain mode" : "Plan mode";
    if (weatherValue) weatherValue.textContent = enabled
      ? "Your days now favor indoor and covered activities."
      : "Switch to rain mode whenever you need indoor ideas.";
    if (weatherFeedback) weatherFeedback.textContent = enabled
      ? "Rain mode is on. A refreshed itinerary and clothing tip are ready."
      : (quiet ? "" : "Your original itinerary ideas are back.");
    if (clothingTip) clothingTip.hidden = !enabled;
    if (plan && !plan.hidden) {
      renderPlannerDays();
      window.dispatchEvent(new Event("roamly:plannerdaysrefreshed"));
    }
  }

  if (weatherButton) weatherButton.addEventListener("click", function () {
    setWeatherMode(!rainModeEnabled, false);
  });
  var changeDialog = document.querySelector("[data-plan-change-dialog]");
  var changeForm = document.querySelector("[data-plan-change-form]");
  var activeChange = null;
  plan.addEventListener("click", function (event) {
    var button = event.target.closest("[data-plan-change]");
    if (!button || !changeDialog || typeof changeDialog.showModal !== "function") return;
    activeChange = { button: button, dayNumber: Number(button.dataset.dayNumber), dayTitle: button.dataset.dayTitle, activityTitle: button.dataset.activityTitle };
    changeDialog.querySelector("[data-change-day-label]").textContent = "DAY " + String(activeChange.dayNumber).padStart(2, "0") + " · " + activeChange.dayTitle;
    changeDialog.querySelector("[data-change-activity-label]").textContent = activeChange.activityTitle;
    changeForm.reset();
    changeForm.dataset.applied = "false";
    changeForm.querySelector('[type="submit"]').innerHTML = 'Update this stop <i class="fa-solid fa-check" aria-hidden="true"></i>';
    var feedback = changeDialog.querySelector("[data-plan-change-feedback]");
    feedback.hidden = true;
    changeDialog.showModal();
  });
  document.querySelectorAll("[data-plan-change-close]").forEach(function (button) { button.addEventListener("click", function () { changeDialog.close(); }); });
  if (changeForm) changeForm.addEventListener("submit", function (event) {
    event.preventDefault();
    if (changeForm.dataset.applied === "true") { changeDialog.close(); return; }
    if (!activeChange || !changeForm.reportValidity()) return;
    var item = activeChange.button.closest(".timeline__item");
    var title = item && item.querySelector(".timeline__title > span");
    if (!title) return;
    var preference = changeForm.elements.namedItem("preference").value.trim();
    title.textContent = preference;
    activeChange.button.dataset.activityTitle = preference;
    activeChange.button.setAttribute("aria-label", "Request a change to " + preference);
    var description = item.querySelector(".timeline__text");
    if (description) description.textContent = "Updated to match your preference.";
    changeForm.dataset.applied = "true";
    var feedback = changeDialog.querySelector("[data-plan-change-feedback]");
    feedback.textContent = "Your itinerary has been updated.";
    feedback.hidden = false;
    changeForm.querySelector('[type="submit"]').innerHTML = 'Done <i class="fa-solid fa-check" aria-hidden="true"></i>';
  });
  var travelerAccess = document.querySelector("[data-traveler-access]");
  function localTravelerText(en, ar) { return document.documentElement.lang === "ar" ? ar : en; }
  function renderTravelerAccess() {
    if (!travelerAccess) return;
    const user = window.RoamlyPlatform?.account();
    travelerAccess.textContent = user?.role === "traveler"
      ? localTravelerText("You’re signed in. You can save plans and contact or book with local partners.", "إنت مسجّل دخول. بتقدر تحفظ خططك، تتواصل مع الشركاء وتحجز.")
      : localTravelerText("Browse and preview a plan without an account. Sign in as a traveler to save, send a message or book.", "تصفّح وعاين خطة بدون حساب. سجّل دخول كمسافر عشان تحفظ أو تراسل أو تحجز.");
  }
  renderTravelerAccess();
  document.addEventListener("roamly:languagechange", renderTravelerAccess);
  function showTravelerOptions() {
    plan.hidden = true;
    const section = document.getElementById("planner-offers");
    const values = readPlannerValues();
    const query = new URLSearchParams({destination:values.destination,travelDate:values.travelDate,travelers:values.travelers,style:values.style});
    if (values.styles?.length) query.set("interests",values.styles.join("|"));
    const cards = document.querySelector(".traveler-path-grid").cloneNode(true);
    const [personal, experiences, packages] = cards.querySelectorAll("a");
    const preview = document.createElement("button");
    preview.type = "button";
    preview.className = "traveler-path";
    preview.dataset.buildTrip = "";
    preview.innerHTML = personal.innerHTML;
    preview.querySelector("strong").textContent = localTravelerText("Preview my plan", "شوف خطّتك");
    personal.replaceWith(preview);
    experiences.href = "adventure-marketplace.html?" + query;
    packages.href = "../agencyDashboard/packages.html?" + query;
    const heading = document.createElement("h2");
    heading.id = "planner-offers-title";
    heading.textContent = localTravelerText("Choose what works for your trip", "اختار اللي بناسب رحلتك");
    const details = document.createElement("p");
    details.className = "traveler-option-summary";
    details.textContent = [values.destination,values.travelDate,values.travelers + localTravelerText(" travelers"," مسافر"),...(values.styles || [])].filter(Boolean).join(" · ");
    const edit = document.createElement("a");
    edit.className = "btn btn--soft";
    edit.href = "#planner-options";
    edit.textContent = localTravelerText("Edit trip details", "عدّل تفاصيل الرحلة");
    section.replaceChildren(heading,details,cards,edit);
    section.hidden = false;
    section.focus();
  }
  if (personalJordan) window.addEventListener("roamly:traveler-options",showTravelerOptions);
  var saveButton = document.querySelector("[data-save-itinerary]");
  if (saveButton) {
    saveButton.addEventListener("click", function () {
      if (personalJordan && window.RoamlyPlatform?.account()?.role !== "traveler") {
        sessionStorage.setItem("roamlyPendingPlanner", JSON.stringify(readPlannerValues()));
        sessionStorage.setItem("roamlyPlannerExplicitResume", "1");
        sessionStorage.setItem("roamlyOpenPlanAfterLogin", "1");
        window.location.href = "sign-in.html?next=ai-planner.html";
        return;
      }
      if (savePlannerItinerary(form, getTravelersCount())) showItinerarySaved(saveButton);
    });
  }

  // Re-render the whole quote (Split Bill included) on every change of the travelers field
  var travelersInput = form.elements.namedItem("travelers");
  if (travelersInput !== null) {
    var syncQuote = function () { renderQuote(getTravelersCount()); };
    travelersInput.addEventListener("input", syncQuote);
    travelersInput.addEventListener("change", syncQuote);
  }

  // Sync once on load: browsers restore form values on reload/back, which
  // would otherwise leave the static HTML prices out of step with the input.
  renderQuote(getTravelersCount());
  document.addEventListener("roamly:currencychange", function () { renderQuote(getTravelersCount()); });

  form.addEventListener("input", function (event) {
    if (event.target.closest('[data-planner-step-panel="documents"]')) return;
    document.getElementById("planner-offers").hidden = true;
    plan.hidden = true;
  });
  document.getElementById("planner-offers").addEventListener("click", function (event) {
    if (!event.target.closest("[data-build-trip]")) return;
    form.dataset.buildTrip = "true";
    form.requestSubmit();
    delete form.dataset.buildTrip;
  });

  form.addEventListener("submit", function (event) {
    event.preventDefault();
    if (form.dataset.generating === "true") return;
    if (!window.RoamlyJourney.onReview()) {
      window.RoamlyJourney.advance();
      return;
    }
    if (!window.RoamlyJourney.validate()) return;
    syncActivityTypes();
    var values = readPlannerValues();
    if (form.dataset.buildTrip !== "true") {
      plan.hidden = true;
      window.dispatchEvent(new CustomEvent(personalJordan ? "roamly:traveler-options" : "roamly:offersrequested", { detail: values }));
      return;
    }
    if (generatedTrip === itinerarySignature(values)) {
      showPlan();
      window.dispatchEvent(new CustomEvent("roamly:planrendered", { detail: values }));

      plan.scrollIntoView({ block: "start" });
      return;
    }

    var email = readPlannerUser();
    if (personalJordan && window.RoamlyPlatform?.account()?.role !== "traveler") {
      showPlan();
      plan.scrollIntoView({block:"start"});
      return;
    }
    if (!email || (window.RoamlyPlatform && !RoamlyPlatform.account())) {
      sessionStorage.setItem("roamlyPendingPlanner", JSON.stringify(readPlannerValues()));
      sessionStorage.setItem("roamlyPlannerExplicitResume", "1");
      window.location.href = "sign-in.html?next=ai-planner.html";
      return;
    }

    form.dataset.generating = "true"; generateButton.disabled = true;
    setGenerateButtonLabel("Preparing your itinerary and offers…");
    window.setTimeout(function(){
      showPlan(); form.dataset.generating = "false"; generateButton.disabled = false;
      if(readRoamlySettings(getRoamlyItineraryEmail()).autoSaveItineraries && savePlannerItinerary(form,getTravelersCount()) && saveButton) showItinerarySaved(saveButton);
      plan.scrollIntoView({behavior:"smooth",block:"start"});
    },700);

  });

  var plannerParams = new URLSearchParams(window.location.search);
  var editTripRequested = plannerParams.get("editTrip") === "1";
  var savedPlanId = plannerParams.get("conciergeId");
  var savedPlanRecord = savedPlanId && readPlannerUser() && readRoamlyItineraries(getRoamlyItineraryEmail()).find(function(item){return item.id===savedPlanId;});
  var resumePlanRequested = Boolean(savedPlanRecord && savedPlanRecord.conciergePlan) || plannerParams.get("resumePlan") === "1";
  if (resumePlanRequested) {
    var savedAdventureContext = null;
    try { savedAdventureContext = JSON.parse(sessionStorage.getItem("roamlyAdventurePlannerContext") || "null"); } catch (error) {}
    var confirmedBookingId = plannerParams.get("bookingId");
    if (confirmedBookingId && window.RoamlyPlatform) {
      var confirmedBooking = RoamlyPlatform.read("roamly-market-requests", []).find(function (booking) {
        return booking.id === confirmedBookingId && booking.travelerEmail === readPlannerUser() && booking.travelerConfirmedAt;
      });
      var bookedPlan = confirmedBooking && confirmedBooking.tripContext && confirmedBooking.tripContext.itinerary;
      if (bookedPlan && bookedPlan.offerBooking) {
        savedAdventureContext = Object.assign({}, bookedPlan, {
          travelDate: bookedPlan.date,
          budget: bookedPlan.budgetStyle,
        });
      }
    }
    if (savedPlanRecord && savedPlanRecord.conciergePlan) {
      var snapshot=savedPlanRecord.conciergePlan;
      savedAdventureContext=Object.assign({},snapshot,{travelDate:snapshot.date,duration:savedPlanRecord.duration,budget:snapshot.budgetStyle||savedPlanRecord.budget});
      if(window.RoamlyPlatform)RoamlyPlatform.write("roamlyLegacyPlan:"+readPlannerUser(),snapshot);
    }
    if (savedAdventureContext) {
      ["origin", "destination", "travelers", "duration", "travelDate", "budget", "style", "providerStyle", "supplierId", "experienceType", "tripPace", "activityLevel", "tripNotes", "vibe", "companions", "priority"].forEach(function (name) {
        var field = form.elements.namedItem(name);
        if (field && savedAdventureContext[name] !== undefined) { if(name==="duration"){var match=Array.from(field.options).find(function(option){return parseInt(option.value)===parseInt(savedAdventureContext[name]);});if(match)field.value=match.value;}else if(name==="style"){field.value=tripStyles.resolve(savedAdventureContext[name])||field.value;}else if(name==="experienceType"){form.dataset.requestedExperienceType=savedAdventureContext[name];}else if(field.tagName!=="SELECT"||Array.from(field.options).some(function(option){return option.value===String(savedAdventureContext[name]);}))field.value = savedAdventureContext[name]; }
      });
      if (typeof savedAdventureContext.interests === "string") form.elements.interests.value = savedAdventureContext.interests;
      window.RoamlyJourney.restore(savedAdventureContext);
      syncActivityTypes(savedAdventureContext.activityTypes); showPlan();
      var restoredDays = Array.from(plan.querySelectorAll(".day-card"));
      (savedAdventureContext.itinerary || []).forEach(function (savedDay, dayIndex) {
        var day = restoredDays[dayIndex]; if (!day) return;
        var title = day.querySelector(".day-card__title"); if (title && savedDay.title) title.textContent = savedDay.title;
        var activityTitles = Array.from(day.querySelectorAll(".timeline__title > span"));
        (savedDay.activities || []).forEach(function (activity, activityIndex) { if (activityTitles[activityIndex]) activityTitles[activityIndex].textContent = activity; });
        day.querySelectorAll("[data-plan-change]").forEach(function (button) { button.dataset.dayTitle = (title && title.textContent) || savedDay.title || ""; var item = button.closest(".timeline__item"), activity = item && item.querySelector(".timeline__title > span"); if (activity) button.dataset.activityTitle = activity.textContent; });
      });

      window.setTimeout(function () {
        window.dispatchEvent(new CustomEvent("roamly:planrendered", { detail: readPlannerValues() }));
        if (editTripRequested) return;
        if (Number.isFinite(savedAdventureContext.plannerScrollY)) window.scrollTo({ top: savedAdventureContext.plannerScrollY, behavior: "instant" });
        else plan.scrollIntoView({ behavior: "smooth", block: "start" });
      }, 80);
      if (!editTripRequested && plannerParams.get("continueCheckout") === "1" && plannerParams.has("bookingId")) window.setTimeout(function () { updatePaymentSummary(); var checkout = document.getElementById("checkout"); if (checkout && typeof checkout.showModal === "function") checkout.showModal(); }, 120);
    } else {

    focusTripForm();

    }
  }

  if (editTripRequested) {

    focusTripForm();

  }

  if (shouldResumeGeneration) {
    window.setTimeout(function () {

      window.RoamlyJourney.showReview();
      if (personalJordan && sessionStorage.getItem("roamlyOpenPlanAfterLogin") === "1") {
        sessionStorage.removeItem("roamlyOpenPlanAfterLogin");
        form.dataset.buildTrip = "true";
      }
      if (typeof form.requestSubmit === "function") form.requestSubmit();
      else form.dispatchEvent(new Event("submit", { bubbles: true, cancelable: true }));
      delete form.dataset.buildTrip;
    }, 80);
  }
}

function showItinerarySaved(button) {
  if (!button) return;
  button.classList.add("is-saved");
  button.innerHTML = '<i class="fa-solid fa-check" aria-hidden="true"></i><span>' +
    (document.documentElement.lang === "ar" ? "انحفظت الخطة" : "Plan saved") + '</span>';
  window.clearTimeout(button._roamlySavedTimer);
  button._roamlySavedTimer = window.setTimeout(function () {
    button.classList.remove("is-saved");
    button.innerHTML = '<i class="fa-regular fa-bookmark" aria-hidden="true"></i><span data-i18n="plannerSavePlan">' +
      (document.documentElement.lang === "ar" ? "احفظي الخطة" : "Save plan") + '</span>';
  }, 2200);
}

function savePlannerItinerary(form, travelers) {
  var email = getRoamlyItineraryEmail();
  var plans = readRoamlyItineraries(email);
  var destinationField = form.elements.namedItem("destination");
  var durationField = form.elements.namedItem("duration");
  var dateField = form.elements.namedItem("travelDate");
  var budgetField = form.elements.namedItem("budget");
  var styleField = form.elements.namedItem("style");
  var destination = String(destinationField && destinationField.value || "Somewhere new").trim() || "Somewhere new";
  var duration = durationField ? durationField.value : "6 days";
  var travelDate = dateField ? dateField.value : "";
  var budget = budgetField ? budgetField.value : "Balanced";
  var style = styleField ? styleField.value : "Culture & Food";
  var matching = plans.find(function (item) {
    return item.destination && item.destination.toLowerCase() === destination.toLowerCase() && item.duration === duration && item.travelers === travelers && item.travelDate === travelDate;
  });
  if (matching) {
    matching.budget = budget;
    matching.style = style;
    matching.travelDate = travelDate;
    matching.updatedAt = Date.now();
  } else {
    plans.unshift({ id: "trip-" + Date.now().toString(36) + Math.random().toString(36).slice(2, 7), destination: destination, duration: duration, travelDate: travelDate, travelers: travelers, budget: budget, style: style, savedAt: Date.now(), status: "upcoming" });
  }
  var active = window.RoamlyPlatform && RoamlyPlatform.read("roamlyLegacyPlan:"+email,null);
  if(active && active.destination===destination && active.date===travelDate){
    var record = matching || plans[0];
    record.conciergePlan = Object.assign({},active,{itinerary:Array.from(document.querySelectorAll('[data-day-list] .day-card')).map(function(day){return {title:day.querySelector('.day-card__title').textContent,activities:Array.from(day.querySelectorAll('.timeline__title > span')).map(function(stop){return stop.textContent;})};})});
  }
  return writeRoamlyItineraries(email, plans);
}

function getRoamlyItineraryEmail() {
  return (sessionStorage.getItem("roamlySignedInEmail") || localStorage.getItem("roamlySignedInEmail") || "guest").toLowerCase();
}

function readRoamlySettings(email) {
  var defaults = { travelers: "2", budget: "Balanced", style: "Culture & Food", rememberDefaults: false, autoSaveItineraries: false };
  try {
    var saved = JSON.parse(localStorage.getItem("roamlyUserSettings:" + email) || "{}");
    return Object.assign(defaults, saved && typeof saved === "object" ? saved : {});
  } catch (error) { return defaults; }
}

function writeRoamlySettings(email, settings) {
  try { localStorage.setItem("roamlyUserSettings:" + email, JSON.stringify(settings)); return true; }
  catch (error) { return false; }
}

function initUserSettings() {
  var page = document.querySelector("[data-settings-page]");
  if (!page) return;
  var email = getRoamlyItineraryEmail();
  var settings = readRoamlySettings(email);
  var form = page.querySelector("[data-settings-form]");
  var profile = {};
  var accounts = [];
  try { profile = JSON.parse(localStorage.getItem("roamlyUserProfile:" + email) || "{}"); } catch (error) {}
  try { accounts = JSON.parse(localStorage.getItem("roamlyLocalAccounts") || "[]"); } catch (error) {}
  var account = accounts.find(function (item) { return item.email === email; });
  var name = profile.fullName || (account && account.name) || (email === "guest" ? "Guest traveler" : email.split("@")[0]);
  page.querySelectorAll("[data-settings-name]").forEach(function (element) { element.textContent = name; });
  page.querySelectorAll("[data-settings-email], [data-settings-account-email]").forEach(function (element) { element.textContent = email === "guest" ? "Sign in to sync this account" : email; });
  page.querySelectorAll("[data-settings-initial]").forEach(function (element) { element.textContent = name.trim().charAt(0).toUpperCase() || "R"; });

  var feedback = page.querySelector("[data-settings-feedback]");
  var autoSaveFeedback = page.querySelector("[data-auto-save-feedback]");
  if (form) {
    form.elements.travelers.value = String(settings.travelers || "2");
    form.elements.budget.value = settings.budget || "Balanced";
    form.elements.style.value = settings.style || "Culture & Food";
    form.elements.rememberDefaults.checked = Boolean(settings.rememberDefaults);
    form.addEventListener("submit", function (event) {
      event.preventDefault();
      settings.travelers = form.elements.travelers.value;
      settings.budget = form.elements.budget.value;
      settings.style = form.elements.style.value;
      settings.rememberDefaults = form.elements.rememberDefaults.checked;
      feedback.textContent = writeRoamlySettings(email, settings) ? "Your travel preferences are saved on this device." : "We couldn’t save your preferences. Check your browser storage settings.";
    });
  }

  var autoSave = page.querySelector("[data-auto-save-toggle]");
  if (autoSave) {
    autoSave.checked = Boolean(settings.autoSaveItineraries);
    autoSave.addEventListener("change", function () {
      settings.autoSaveItineraries = autoSave.checked;
      var saved = writeRoamlySettings(email, settings);
      autoSaveFeedback.textContent = saved ? (autoSave.checked ? "New generated plans will be saved automatically." : "Plans will only be saved when you choose Save Plan.") : "We couldn’t save this preference.";
    });
  }

  var exportButton = page.querySelector("[data-export-itineraries]");
  var exportFeedback = page.querySelector("[data-export-feedback]");
  if (exportButton) {
    exportButton.addEventListener("click", function () {
      var itineraries = readRoamlyItineraries(email);
      var exportedAt = new Date().toLocaleString();
      var lines = [
        "ROAMLY — YOUR TRAVEL DATA",
        "Downloaded: " + exportedAt,
        "Account: " + (email === "guest" ? "Guest" : email),
        "Display currency: " + selectedCurrencyCode(),
        "",
        "TRAVEL PREFERENCES",
        "Usual travelers: " + settings.travelers,
        "Budget style: " + settings.budget,
        "Favorite trip style: " + settings.style,
        "Remember defaults: " + (settings.rememberDefaults ? "Yes" : "No"),
        "Automatically save plans: " + (settings.autoSaveItineraries ? "Yes" : "No"),
        "",
        "SAVED ITINERARIES"
      ];
      if (!itineraries.length) lines.push("No itineraries saved yet.");
      itineraries.forEach(function (item, index) {
        lines.push(
          "",
          (index + 1) + ". " + item.destination,
          "   Trip length: " + item.duration,
          "   Travelers: " + item.travelers,
          "   Budget: " + item.budget,
          "   Travel style: " + item.style,
          "   Saved: " + new Date(item.updatedAt || item.savedAt).toLocaleDateString(),
          "   Status: " + (item.status || "upcoming")
        );
      });
      var blob = new Blob(["\uFEFF" + lines.join("\r\n")], { type: "text/plain;charset=utf-8" });
      var url = URL.createObjectURL(blob);
      var link = document.createElement("a");
      link.href = url;
      link.download = "roamly-travel-data.txt";
      document.body.appendChild(link);
      link.click();
      link.remove();
      window.setTimeout(function () { URL.revokeObjectURL(url); }, 1000);
      exportFeedback.textContent = "Your travel data download is ready.";
    });
  }
}

function readRoamlyItineraries(email) {
  try {
    var value = JSON.parse(localStorage.getItem("roamlyItineraries:" + email) || "[]");
    return Array.isArray(value) ? value : [];
  } catch (error) { return []; }
}

function writeRoamlyItineraries(email, items) {
  try { localStorage.setItem("roamlyItineraries:" + email, JSON.stringify(items)); }
  catch (error) { return false; }
  return true;
}

function initItineraries() {
  var page = document.querySelector("[data-itineraries-page]");
  if (!page) return;
  var email = getRoamlyItineraryEmail();
  var list = page.querySelector("[data-itinerary-list]");
  var empty = page.querySelector("[data-itinerary-empty]");
  var count = page.querySelector("[data-itinerary-count]");
  var feedback = page.querySelector("[data-itinerary-feedback]");
  var filters = page.querySelectorAll("[data-itinerary-filter]");
  var activeFilter = "all";
  var items = readRoamlyItineraries(email);

  function makeMeta(icon, text) {
    var span = document.createElement("span");
    var glyph = document.createElement("i");
    glyph.className = "fa-solid " + icon;
    glyph.setAttribute("aria-hidden", "true");
    span.appendChild(glyph);
    span.appendChild(document.createTextNode(text));
    return span;
  }

  function render() {
    list.textContent = "";
    count.textContent = String(items.length);
    page.querySelector('[data-filter-count="all"]').textContent = String(items.length);
    page.querySelector('[data-filter-count="upcoming"]').textContent = String(items.filter(function (item) { return item.status !== "archived"; }).length);
    var visibleItems = items.filter(function (item) { return activeFilter === "all" || item.status !== "archived"; });
    empty.hidden = items.length > 0;
    page.querySelector(".itinerary-filters").hidden = items.length === 0;
    visibleItems.forEach(function (item, index) {
      var card = document.createElement("article");
      card.className = "itinerary-card";
      card.style.animationDelay = Math.min(index * 70, 280) + "ms";
      var cover = document.createElement("div");
      cover.className = "itinerary-card__cover";
      var orbit = document.createElement("span");
      orbit.className = "itinerary-card__cover-orbit";
      orbit.setAttribute("aria-hidden", "true");
      var badge = document.createElement("span");
      badge.className = "itinerary-card__badge";
      badge.textContent = item.status === "archived" ? "Past idea" : "Journey idea";
      var destination = document.createElement("h3");
      destination.className = "itinerary-card__destination";
      var pin = document.createElement("i");
      pin.className = "fa-solid fa-location-dot";
      pin.setAttribute("aria-hidden", "true");
      destination.appendChild(pin);
      destination.appendChild(document.createTextNode(item.destination));
      cover.append(orbit, badge, destination);

      var body = document.createElement("div");
      body.className = "itinerary-card__body";
      var meta = document.createElement("div");
      meta.className = "itinerary-card__meta";
      meta.append(
        makeMeta("fa-calendar-days", item.duration),
        makeMeta("fa-user-group", item.travelers + (item.travelers === 1 ? " traveler" : " travelers")),
        makeMeta("fa-compass", item.style),
        makeMeta("fa-wallet", item.budget)
      );
      var footer = document.createElement("div");
      footer.className = "itinerary-card__footer";
      var saved = document.createElement("span");
      saved.className = "itinerary-card__saved";
      saved.textContent = "Saved " + new Date(item.updatedAt || item.savedAt).toLocaleDateString(undefined, { month: "short", day: "numeric", year: "numeric" });
      var actions = document.createElement("div");
      actions.className = "itinerary-card__actions";
      var resume = document.createElement("a");
      resume.className = "itinerary-card__open";
      resume.href = "ai-planner.html?" + new URLSearchParams({ destination: item.destination, travelers: String(item.travelers), duration: item.duration, budget: item.budget, style: item.style, ...(item.conciergePlan ? { conciergeId: item.id } : {}) }).toString();
      resume.innerHTML = 'Continue planning <i class="fa-solid fa-arrow-right" aria-hidden="true"></i>';
      var remove = document.createElement("button");
      remove.type = "button";
      remove.className = "itinerary-card__remove";
      remove.setAttribute("aria-label", "Remove " + item.destination + " from saved itineraries");
      remove.innerHTML = '<i class="fa-regular fa-trash-can" aria-hidden="true"></i>';
      remove.addEventListener("click", function () {
        items = items.filter(function (entry) { return entry.id !== item.id; });
        writeRoamlyItineraries(email, items);
        feedback.textContent = "That itinerary has been removed from your trips.";
        render();
      });
      actions.append(resume, remove);
      footer.append(saved, actions);
      body.append(meta, footer);
      card.append(cover, body);
      list.appendChild(card);
    });
  }

  filters.forEach(function (button) {
    button.addEventListener("click", function () {
      activeFilter = button.getAttribute("data-itinerary-filter");
      filters.forEach(function (filter) { filter.classList.toggle("is-active", filter === button); });
      render();
    });
  });
  render();
}

function initDestinationFilter() {
  var root = document.querySelector("[data-filter]");
  if (root === null) return;

  var chips = root.querySelectorAll("[data-region-chip]");
  var searchInput = root.querySelector("[data-filter-search]");
  var cards = document.querySelectorAll("[data-region]");
  var emptyMessage = document.querySelector("[data-filter-empty]");
  var recommendationMessage = document.querySelector("[data-recommendation]");
  var recommendationText = document.querySelector("[data-recommendation-text]");
  var currentSelectedRegion = "all";
  var recommendedCard = null;

  function prepareRecommendation() {
    var params = new URLSearchParams(window.location.search);
    var vibeValue = (params.get("vibe") || "").toLowerCase();
    var rangeValue = params.get("range") || "";
    var vibe = "";

    if (/honeymoon|relax/.test(vibeValue)) { vibe = "relax"; }
    else if (/family/.test(vibeValue)) { vibe = "family"; }
    else if (/adventure|outdoors/.test(vibeValue)) { vibe = "adventure"; }
    else if (/culinary|food/.test(vibeValue)) { vibe = "food"; }
    else if (/culture/.test(vibeValue)) { vibe = "culture"; }

    if (!vibe && !rangeValue) return;

    var rankedCards = Array.prototype.slice.call(cards).map(function (card, index) {
      var cardVibes = (card.getAttribute("data-vibes") || "").split(/\s+/);
      var score = cardVibes.indexOf(vibe) !== -1 ? 8 : 0;
      return { card: card, score: score, index: index };
    }).sort(function (a, b) {
      return (b.score - a.score) || (a.index - b.index);
    });

    var grid = rankedCards[0].card.parentElement;
    rankedCards.forEach(function (entry) { grid.appendChild(entry.card); });
    recommendedCard = rankedCards[0].card;
    recommendedCard.classList.add("is-recommended");

    var media = recommendedCard.querySelector(".dest-card__media");
    if (media !== null) {
      var badge = document.createElement("span");
      badge.className = "dest-card__match-badge";
      badge.innerHTML = '<i class="fa-solid fa-sparkles" aria-hidden="true"></i> Top match';
      media.appendChild(badge);
    }

    if (recommendationText !== null) {
      var destinationName = recommendedCard.querySelector(".dest-card__title").textContent.trim();
      var suggestion = "Suggested starting point for your trip";
      recommendationText.textContent = (window.RoamlyI18n?.translate(suggestion) || suggestion) + " · " + destinationName;
    }
    if (recommendationMessage !== null) recommendationMessage.hidden = false;
  }

  function applyFilters() {
    var query = searchInput.value.trim().toLowerCase();
    var shownCount = 0;

    for (var i = 0; i < cards.length; i++) {
      var card = cards[i];
      var cardRegion = card.getAttribute("data-region");
      var cardText = card.textContent.toLowerCase();

      var matchesRegion = (currentSelectedRegion === "all") || (cardRegion.indexOf(currentSelectedRegion) !== -1);
      var matchesText = (cardText.indexOf(query) !== -1);

      if (matchesRegion === true && matchesText === true) {
        card.hidden = false;
        shownCount++;
      } else {
        card.hidden = true;
      }
    }

    if (emptyMessage !== null) {
      emptyMessage.hidden = (shownCount > 0);
    }
    if (recommendationMessage !== null && recommendedCard !== null) {
      recommendationMessage.hidden = recommendedCard.hidden;
    }
  }

  for (var j = 0; j < chips.length; j++) {
    chips[j].addEventListener("click", function () {
      currentSelectedRegion = this.getAttribute("data-region-chip");
      for (var k = 0; k < chips.length; k++) {
        chips[k].setAttribute("aria-pressed", (chips[k] === this) ? "true" : "false");
      }
      applyFilters();
    });
  }

  searchInput.addEventListener("input", applyFilters);
  prepareRecommendation();
  applyFilters();
}

function initSignInJourney() {
  var form = document.querySelector("[data-signin-form]");
  if (!form) return;

  var film = document.querySelector(".auth-film");
  var filmVideo = document.querySelector(".auth-film__video");
  var routeLayer = document.getElementById("authTakeoffLayer");
  var route = document.getElementById("authTakeoffRoute");
  var revealPath = document.getElementById("authTakeoffReveal");
  var departure = document.getElementById("authTakeoffDeparture");
  var takeoffPlane = document.getElementById("authTakeoffPlane");
  var arrival = document.getElementById("authArrival");
  var reduceMotion = window.matchMedia && window.matchMedia("(prefers-reduced-motion: reduce)").matches;

  function placeIdlePlane() {
    if (!film || !routeLayer || !route || !revealPath || !takeoffPlane || document.body.classList.contains("is-taking-off")) return;
    var width = window.innerWidth;
    var height = window.innerHeight;
    var bounds = film.getBoundingClientRect();
    var startX = bounds.top > height ? width * .78 : bounds.left + bounds.width * .78;
    var startY = bounds.top > height ? height * .87 : bounds.top + bounds.height * .88;
    var planeWidth = Math.min(220, Math.max(155, bounds.width * .19));
    var planeHeight = planeWidth * 150 / 280;
    routeLayer.setAttribute("viewBox", "0 0 " + width + " " + height);
    routeLayer.setAttribute("width", width);
    routeLayer.setAttribute("height", height);
    route.setAttribute("d", "M " + (startX - width * .31) + " " + (startY + height * .07) + " C " + (startX - width * .22) + " " + (startY - height * .14) + ", " + (startX - width * .09) + " " + (startY + height * .13) + ", " + startX + " " + startY);
    revealPath.setAttribute("d", route.getAttribute("d"));
    route.style.strokeDasharray = "5 12";
    route.style.strokeDashoffset = "0";
    var idleRouteLength = revealPath.getTotalLength();
    revealPath.style.strokeDasharray = idleRouteLength + " " + idleRouteLength;
    revealPath.style.strokeDashoffset = "0";
    if (departure) { departure.setAttribute("cx", startX); departure.setAttribute("cy", startY); }
    takeoffPlane.style.width = planeWidth + "px";
    takeoffPlane.style.height = planeHeight + "px";
    takeoffPlane.style.left = startX + "px";
    takeoffPlane.style.top = startY + "px";
    takeoffPlane.style.transform = "translate(-50%,-50%) perspective(900px) rotateX(12deg) rotateY(-8deg) rotate(42deg) scale(1)";
  }
  placeIdlePlane();
  window.addEventListener("resize", placeIdlePlane);

  if (film && filmVideo && !reduceMotion) {
    film.addEventListener("pointermove", function (event) {
      if (event.pointerType === "touch" || window.innerWidth <= 700) return;
      var bounds = film.getBoundingClientRect();
      var x = (event.clientX - bounds.left) / bounds.width - 0.5;
      var y = (event.clientY - bounds.top) / bounds.height - 0.5;
      filmVideo.style.transform = "scale(1) rotateX(" + (-y * 1.8) + "deg) rotateY(" + (x * 2.4) + "deg)";
    });
    film.addEventListener("pointerleave", function () { filmVideo.style.transform = "scale(1)"; });
  }

  var email = form.querySelector('[name="email"]');
  var password = form.querySelector('[name="password"]');
  var confirmPassword = form.querySelector('[name="confirmPassword"]');
  var fullName = form.querySelector('[name="fullName"]');
  var terms = form.querySelector('[name="terms"]');
  var feedback = form.querySelector("[data-auth-message]");
  var title = document.getElementById("auth-title");
  var intro = document.getElementById("authIntro");
  var submitLabel = form.querySelector("[data-submit-label]");
  var switchPrompt = document.querySelector("[data-switch-prompt]");
  var switchButton = document.querySelector("[data-auth-switch]");
  var loginOnly = document.querySelectorAll("[data-login-only]");
  var registerOnly = document.querySelectorAll("[data-register-only]");
  var mode = "login";
  var accountType = form.elements.accountType;
  var passwordField = form.querySelector("[data-password-field]");
  var codeField = form.querySelector("[data-code-field]");
  var codeInput = form.elements.code;
  var codeStart = form.querySelector("[data-code-start]");
  var codeResend = form.querySelector("[data-code-resend]");
  var stepList = form.querySelector("[data-role-steps]");
  var progress = form.querySelector("[data-progress]");
  var backButton = form.querySelector("[data-part-back]");
  // A new account is filled in one short part at a time. Only a host describes her home, her dishes and her days.
  const rolePartNames = { traveler: ["role", "account"], supplier: ["role", "account", "company"], agency: ["role", "account", "company"], host: ["role", "account", "home", "food", "days"] };
  const partCopy = {
    role: ['<span>Join Roamly</span>', "Choose how you will use Roamly."],
    account: ['<span>Your details</span>', "We use them to sign you in and to reach you."],
    company: ['<span>Your business</span>', "Our team checks these details before opening your workspace."],
    home: ['<span>You and your home</span>', "Tell us where you welcome your guests."],
    food: ['<span>Your cooking</span>', "Tap the dishes you cook. The photos help you get chosen."],
    days: ['<span>Your guests</span>', "Choose what suits you. You can change it at any time."]
  };
  let part = 0;
  var applicationLink = document.getElementById("application-inbox-link");
  var resendTimer = 0;
  var canResend = false;

  // The path from a new account to its first page. Each role sees only its own steps.
  const roleSteps = {
    traveler: ["Confirm your email", "Start planning your trip"],
    host: ["Confirm your email", "Roamly reviews your application", "Choose a new password", "Open your free workspace"],
    supplier: ["Confirm your email", "Roamly reviews your application", "Choose a new password", "Pay the one-time registration fee", "Choose a monthly or annual plan and pay", "Open your workspace"]
  };
  roleSteps.agency = roleSteps.supplier;

  function showSteps(role, current) {
    const steps = roleSteps[role];
    form.querySelector("[data-role-next]").hidden = !steps;
    form.querySelector("[data-next-title]").hidden = current >= 0;
    stepList.replaceChildren(...(steps || []).map((text, index) => {
      const item = document.createElement("li");
      item.textContent = text;
      if (index < current) item.className = "is-done";
      if (index === current) item.setAttribute("aria-current", "step");
      return item;
    }));
  }
  var confirmField = confirmPassword.closest("label");
  function partNames() { return rolePartNames[accountType.value]; }
  function currentPart() { return form.querySelector('[data-part="' + (mode === "register" ? partNames()[part] : "account") + '"]'); }
  function showPart(index, focus) {
    part = index;
    const registering = mode === "register", names = partNames(), last = part === names.length - 1;
    form.querySelectorAll("[data-part]").forEach(function (element) { element.hidden = element !== currentPart(); });
    progress.hidden = !registering;
    backButton.hidden = !registering || part === 0;
    form.querySelector("[data-terms-field]").hidden = !registering || !last;
    if (!registering) return;
    progress.replaceChildren(...names.map(function (name, place) {
      const item = document.createElement("li");
      if (place < part) item.className = "is-done";
      if (place === part) item.setAttribute("aria-current", "step");
      item.dataset.userContent = "";
      item.textContent = place < part ? "✓" : place + 1;
      return item;
    }));
    title.innerHTML = partCopy[names[part]][0];
    intro.textContent = partCopy[names[part]][1];
    submitLabel.textContent = last ? "Create Account" : "Continue";
    showSteps(last ? accountType.value : "", -1);
    feedback.hidden = true;
    if (!focus) return;
    form.closest(".auth-panel").scrollTop = 0;
    if (window.innerWidth <= 700) window.scrollTo(0, 0);
    currentPart().querySelector("input:not([type=file]):not([type=checkbox]),select")?.focus({ preventScroll: true });
  }
  function partIsReady() {
    const wrong = [...currentPart().querySelectorAll("input,select,textarea")].find(field => !field.closest("[hidden]") && !field.checkValidity());
    if (wrong) { wrong.reportValidity(); return false; }
    if (partNames()[part] === "account" && password.value !== confirmPassword.value) { showMessage("The two passwords are not the same.", true); return false; }
    if (partNames()[part] === "account" && !/^(?=.*[a-z])(?=.*[A-Z])(?=.*\d)(?=.*[^A-Za-z\d])/.test(password.value)) {
      showMessage("Use at least 6 characters with upper and lower case letters, a number and a symbol.", true);
      return false;
    }
    if (partNames()[part] === "food" && !form.querySelector('[name="host.dishes"]:checked') && !form.elements["host.otherDishes"].value.trim()) {
      showMessage("Choose at least one dish you cook.", true);
      return false;
    }
    return true;
  }
  backButton.addEventListener("click", function () { showPart(part - 1, true); });
  function updateCompanyField() {
    const phoneField = form.querySelector("[data-phone-field]");
    phoneField.hidden = mode !== "register" || accountType.value === "traveler";
    form.elements.phone.required = !phoneField.hidden;
    form.querySelector("[data-password-hint]").hidden = mode !== "register" && mode !== "password";
    const agencyField = form.querySelector("[data-agency-field]");
    agencyField.hidden = mode !== "register" || accountType.value !== "agency";
    form.elements.agencyLicense.required = !agencyField.hidden;
    const supplierField = form.querySelector("[data-supplier-field]");
    supplierField.hidden = mode !== "register" || accountType.value !== "supplier";
    form.elements.supplierRegistration.required = !supplierField.hidden;
    confirmField.hidden = mode !== "register" && mode !== "password";
    confirmPassword.required = !confirmField.hidden;
  }
  form.addEventListener("input", function () { if (mode === "register") feedback.hidden = true; });
  form.querySelector(".role-cards").addEventListener("change", function () {
    updateCompanyField();
    showPart(0);
  });

  function showMessage(text, isError) {
    feedback.textContent = window.RoamlyI18n?.translate(text) || text;
    feedback.className = "auth-message" + (isError ? " is-error" : "");
    feedback.hidden = false;
  }

  function setMode(nextMode) {
    mode = nextMode;
    document.body.dataset.authMode = mode;
    window.clearInterval(resendTimer);
    updateCompanyField();
    var registering = mode === "register";
    var signingIn = mode === "login";
    const copy = {
      login: ['Welcome <span>back.</span>', "Sign in to pick up where your next great journey begins.", "Sign In"],
      register: ['Create your <span>account.</span>', "A few details now, and your next journey is closer.", "Create Account"],
      request: ['Sign in with a <span>code.</span>', "Enter your email and we will send you a 6-digit code. No password needed.", "Send code"],
      code: ['Check your <span>inbox.</span>', "Enter the 6-digit code from the latest email. It works for 10 minutes.", "Confirm code"],
      password: ['Choose a new <span>password.</span>', "Your application is approved. Choose a new password to continue.", "Save and continue"],
      status: ['<span>Your application</span>', "This is where your application stands now.", ""]
    }[mode];
    title.innerHTML = copy[0];
    intro.textContent = copy[1];
    submitLabel.textContent = copy[2];
    switchPrompt.textContent = signingIn ? "New to Roamly?" : registering ? "Already have an account?" : "";
    switchButton.textContent = signingIn ? "Create an account" : registering ? "Sign in" : "Back to sign in";
    form.querySelector(".auth-submit").hidden = mode === "status";
    email.closest("label").hidden = mode === "status" || mode === "password";
    passwordField.hidden = !signingIn && !registering && mode !== "password";
    form.querySelector("[data-password-label]").textContent = mode === "password" ? "New password" : "Password";
    codeField.hidden = mode !== "code";
    codeInput.required = mode === "code";
    codeInput.value = "";
    codeResend.hidden = mode !== "code" || !canResend;
    applicationLink.hidden = true;
    showSteps("", -1);
    loginOnly.forEach(function (element) { element.hidden = !signingIn; });
    registerOnly.forEach(function (element) { element.hidden = !registering; });
    fullName.required = registering;
    updateCompanyField();
    password.autocomplete = registering || mode === "password" ? "new-password" : "current-password";
    confirmPassword.autocomplete = "new-password";
    feedback.hidden = true;
    feedback.textContent = "";
    showPart(0);
  }

  function readAccounts() {
    try { return JSON.parse(localStorage.getItem("roamlyLocalAccounts") || "[]"); }
    catch (error) { return []; }
  }

  function playTakeoff(onComplete) {
    var layer = routeLayer;
    var plane = takeoffPlane;
    var brand = document.querySelector(".auth-brand");
    function showArrival() {
      if (arrival && brand) {
        var brandBounds = brand.getBoundingClientRect();
        arrival.style.left = (brandBounds.left + brandBounds.width * .5) + "px";
        arrival.style.top = (brandBounds.bottom + 9) + "px";
        arrival.classList.add("is-visible");
        window.setTimeout(onComplete, 420);
      } else window.setTimeout(onComplete, 450);
    }
    if (!layer || !route || !plane || !film || !filmVideo || !brand || (window.matchMedia && window.matchMedia("(prefers-reduced-motion: reduce)").matches)) {
      showArrival();
      return;
    }

    var width = window.innerWidth;
    var height = window.innerHeight;
    layer.setAttribute("viewBox", "0 0 " + width + " " + height);
    layer.setAttribute("width", width);
    layer.setAttribute("height", height);
    var filmBounds = film.getBoundingClientRect();
    var brandBounds = brand.getBoundingClientRect();
    var sourceIsBelowViewport = filmBounds.top > height;
    var startX = sourceIsBelowViewport ? width * .78 : filmBounds.left + filmBounds.width * .78;
    var startY = sourceIsBelowViewport ? height * .87 : filmBounds.top + filmBounds.height * .88;
    var planeWidth = Math.min(220, Math.max(155, filmBounds.width * .19));
    var planeHeight = planeWidth * 150 / 280;
    plane.style.width = planeWidth + "px";
    plane.style.height = planeHeight + "px";
    plane.style.left = startX + "px";
    plane.style.top = startY + "px";
    var endX = brandBounds.left + brandBounds.width * .54;
    var endY = brandBounds.top + brandBounds.height * .46;
    var curve = "M " + startX + " " + startY + " C " + (startX - width * .08) + " " + (startY - height * .26) + ", " + (endX + width * .32) + " " + (endY + height * .64) + ", " + endX + " " + endY;
    route.setAttribute("d", curve);
    var routeLength = route.getTotalLength();
    route.style.strokeDasharray = "5 12";
    route.style.strokeDashoffset = "0";
    revealPath.setAttribute("d", curve);
    revealPath.style.strokeDasharray = "0 " + routeLength;
    revealPath.style.strokeDashoffset = "0";
    if (departure) { departure.setAttribute("cx", startX); departure.setAttribute("cy", startY); }
    var initialAngle = Math.atan2(-height * .26, -width * .08) * 180 / Math.PI - 180;
    plane.style.transform = "translate(-50%,-50%) perspective(900px) rotateX(16deg) rotateY(-8deg) rotate(" + initialAngle + "deg) scale(1)";
    document.body.classList.add("is-taking-off");

    var startTime = 0;
    var duration = 1450;
    function fly(timestamp) {
      if (!startTime) startTime = timestamp;
      var progress = Math.min((timestamp - startTime) / duration, 1);
      var eased = 1 - Math.pow(1 - progress, 3);
      var distance = routeLength * eased;
      var point = route.getPointAtLength(distance);
      var next = route.getPointAtLength(Math.min(distance + 3, routeLength));
      // The stylized aircraft's nose points left in its source frame.
      var angle = Math.atan2(next.y - point.y, next.x - point.x) * 180 / Math.PI - 180;
      var scale = 1 - eased * .58;
      plane.style.left = point.x + "px";
      plane.style.top = point.y + "px";
      plane.style.transform = "translate(-50%,-50%) perspective(900px) rotateX(" + (16 - eased * 8) + "deg) rotateY(" + (-8 + eased * 18) + "deg) rotate(" + angle + "deg) scale(" + scale + ")";
      revealPath.style.strokeDasharray = distance + " " + routeLength;
      if (progress < 1) window.requestAnimationFrame(fly);
      else showArrival();
    }
    window.requestAnimationFrame(fly);
  }

  function saveAndEnter(emailValue, remember) {
    sessionStorage.removeItem("roamlyPasswordSetupEmail");
    if (remember) {
      localStorage.setItem("roamlySignedInEmail", emailValue);
      sessionStorage.removeItem("roamlySignedInEmail");
    } else {
      sessionStorage.setItem("roamlySignedInEmail", emailValue);
      localStorage.removeItem("roamlySignedInEmail");
    }
    showMessage(mode === "register" ? "Your Roamly account is ready. Signing you in..." : "Welcome back. Your journey is ready.", false);
    form.querySelector(".auth-submit").disabled = true;
    var nextPage = new URLSearchParams(window.location.search).get("next");
    var signedAccount = readAccounts().find(function (account) { return account.email === emailValue; });
      var destination = nextPage === "workflow-notifications" ? "/inbox/notifications"
      : signedAccount?.role === "admin" ? "../adminDashboard/overview"
      : signedAccount?.role === "supplier" ? "/supplierDashboard/catalog/overview"
      : signedAccount?.role === "agency" ? "/agencyDashboard/package-studio"
      : signedAccount?.role === "host" ? "../hosting/overview"
      : /^service-chat-[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}$/i.test(nextPage || "")
      ? "/inbox/service/" + nextPage.slice("service-chat-".length)
      : nextPage === "roamly-assistant" ? "/assistant"
      : nextPage === "community" ? "/travelerDashboard/community.html"
      : nextPage === "jordan-plan" ? "/jordan/plan/result"
      : nextPage === "resume-reservation" ? "/jordan/reserve/resume"
      : (nextPage === "../agencyDashboard/packages.html" || nextPage?.startsWith("../agencyDashboard/packages.html?")) ? nextPage
      : /^package-change-[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}$/i.test(nextPage || "")
      ? "/package-changes/start/" + nextPage.slice("package-change-".length)
      : nextPage && nextPage.indexOf("adventure-marketplace.html") === 0
      ? nextPage
      : nextPage === "ai-planner.html" && sessionStorage.getItem("roamlyPendingPlanner")
      ? "ai-planner.html?resume=1"
      : nextPage?.startsWith("payment.html?order=") ? nextPage
      : nextPage === "pricing.html" || nextPage === "payment.html" || nextPage === "ai-planner.html" || nextPage === "profile.html?view=friends" ? nextPage
      : "index.html";
    const finish = () => {
      window.clearTimeout(redirectFallback);
      window.location.href = destination;
    };
    const redirectFallback = window.setTimeout(finish, 2400);
    playTakeoff(finish);
  }

  switchButton.addEventListener("click", function () {
    password.value = "";
    confirmPassword.value = "";
    canResend = false;
    setMode(mode === "login" ? "register" : "login");
  });

  // The password stays in the form until the code is accepted, because a new account needs it to ask for another code.
  function openCode(role) {
    canResend = true;
    setMode("code");
    showSteps(role, 0);
    waitToResend();
    codeInput.focus();
  }

  function waitToResend() {
    let seconds = 60;
    const label = () => window.RoamlyI18n?.translate("Send a new code") || "Send a new code";
    const tick = () => {
      codeResend.disabled = seconds > 0;
      codeResend.textContent = seconds > 0 ? label() + " (" + seconds + ")" : "Send a new code";
      if (seconds-- <= 0) window.clearInterval(resendTimer);
    };
    window.clearInterval(resendTimer);
    resendTimer = window.setInterval(tick, 1000);
    tick();
  }

  function requestCode() {
    return send("/account/session/code/request", { email: email.value.trim().toLowerCase(), password: password.value || null });
  }

  codeStart.addEventListener("click", function () {
    password.value = "";
    setMode("request");
    email.focus();
  });
  codeResend.addEventListener("click", function () {
    codeResend.disabled = true;
    requestCode().then(function () {
      waitToResend();
      showMessage("We sent a new code. Use the latest email.", false);
    }).catch(function (error) {
      codeResend.disabled = false;
      showMessage(error.message, true);
    });
  });
  if (new URLSearchParams(location.search).get("step") === "code") setMode("code");
  const registrationRole = new URLSearchParams(location.search).get("register");
  if (["agency", "supplier", "host"].includes(registrationRole)) {
    accountType.value = registrationRole;
    setMode("register");
    showPart(1);
  }
  document.querySelectorAll(".auth-password-toggle").forEach(function (toggle) {
    toggle.addEventListener("click", function () {
      var showing = password.type === "password";
      password.type = showing ? "text" : "password";
      toggle.setAttribute("aria-label", showing ? "Hide password" : "Show password");
      toggle.innerHTML = '<i class="fa-regular ' + (showing ? "fa-eye-slash" : "fa-eye") + '" aria-hidden="true"></i>';
      password.focus();
    });
  });

  form.addEventListener("submit", function (event) {
    event.preventDefault();
    var emailValue = email.value.trim().toLowerCase();
    var passwordValue = password.value;
    if (mode === "request" || mode === "code") {
      if (!email.validity.valid || !emailValue) { showMessage("Enter a valid email address.", true); return; }
      if (mode === "request") {
        submitAccount(requestCode, false, () => {
          openCode();
          showMessage("If this email has a confirmed Roamly account, the code is on its way. New account? Sign in with your password first.", false);
        });
        return;
      }
      // ٠-٩ from an Arabic keyboard are accepted too.
      if (!/^[0-9٠-٩]{6}$/.test(codeInput.value.trim())) { showMessage("Enter the 6-digit code from your email.", true); return; }
      const keep = form.elements.remember.checked;
      submitAccount(() => send("/account/session/code", { email: emailValue, code: codeInput.value.trim(), remember: keep }), keep);
      return;
    }
    if (mode === "password") {
      if (passwordValue.length < 6 || passwordValue !== confirmPassword.value) { showMessage("Enter the new password twice, with at least 6 characters.", true); return; }
      const keep = form.elements.remember.checked;
      submitAccount(() => send("/account/session/new-password", { password: passwordValue, remember: keep }), keep);
      return;
    }
    if (mode === "register") {
      if (!partIsReady()) return;
      if (part < partNames().length - 1) { showPart(part + 1, true); return; }
    }
    if (!email.validity.valid || !emailValue || passwordValue.length < 6) {
      showMessage("Enter a valid email address and your password.", true);
      return;
    }
    const registering = mode === "register";
    if (registering && !terms.checked) {
      showMessage("Agree to the terms to create your account.", true);
      return;
    }
    const remember = form.elements.remember.checked;
    submitAccount(() => registering ? send("/account/registration", registration(emailValue)) :
      send("/account/session", { email: emailValue, password: passwordValue, remember }), remember);
  });

  // Sent as a form because a host can add photos. The other roles send only their own fields.
  function registration(emailValue) {
    const role = accountType.value, data = new FormData();
    const add = (name, value) => { if (value) data.append(name, value); };
    add("name", fullName.value.trim());
    add("email", emailValue);
    add("password", password.value);
    add("role", role);
    add("terms", String(terms.checked));
    add("language", document.documentElement.lang);
    if (role !== "traveler") add("phone", form.elements.phone.value.trim());
    if (role === "supplier" || role === "agency") {
      add("company", form.elements.company.value.trim());
      add("registration", form.elements[role === "agency" ? "agencyLicense" : "supplierRegistration"].value.trim());
    }
    if (role === "host") for (const [name, value] of new FormData(form)) if (name.startsWith("host.") && (typeof value === "string" || value.size)) data.append(name, value);
    return data;
  }

  const quickCards = [...document.querySelectorAll("[data-quick-role]")];
  quickCards.forEach((card) => card.addEventListener("click", () => {
    if (mode === "login") submitAccount(() => send("/account/session", { quickRole: card.dataset.quickRole }), false);
  }));

  function send(url, payload) {
    return fetch(url, {
      method: "POST",
      headers: { ...(payload instanceof FormData ? {} : { "Content-Type": "application/json" }), RequestVerificationToken: form.elements.__RequestVerificationToken.value },
      body: payload instanceof FormData ? payload : JSON.stringify(payload)
    }).then(async function (response) {
      const result = await response.json().catch(() => ({}));
      if (!response.ok) throw new Error(result.message || Object.values(result.errors || {}).flat().join(" ")
        || (response.status === 429 ? "Too many attempts. Wait a few minutes and try again." : "Check your account details and try again."));
      return result;
    });
  }

  function submitAccount(request, remember, done) {
    const submitButton = form.querySelector(".auth-submit");
    if (submitButton.disabled) return;
    feedback.hidden = true;
    submitButton.disabled = true;
    quickCards.forEach(card => { card.disabled = true; });
    request().then(function (profile) {
      if (done) { done(); return; }
      if (profile.state === "verifyEmail") {
        const role = mode === "register" ? accountType.value : "";
        email.value = profile.email;
        openCode(role);
        showMessage("We sent a 6-digit code to your email.", false);
        return;
      }
      password.value = "";
      confirmPassword.value = "";
      if (profile.state === "pending" || profile.state === "rejected") {
        const rejected = profile.state === "rejected";
        setMode("status");
        if (!rejected) showSteps(profile.role, 1);
        applicationLink.hidden = !profile.canMessage;
        showMessage(rejected ? "Your application was declined." : "Your email is confirmed and your application is under review. We will email you the decision.", rejected);
        if (profile.note) {
          // The team wrote this note, so it stays exactly as written in both languages.
          const note = document.createElement("p");
          note.dataset.userContent = "";
          note.dir = "auto";
          note.textContent = profile.note;
          feedback.append(note);
        }
        return;
      }
      if (profile.state === "changePassword") {
        setMode("password");
        showSteps(profile.role, 2);
        password.focus();
        return;
      }
      if (profile.state === "subscriptionRequired") {
        window.location.href = "/subscriptions";
        return;
      }
      const accounts = readAccounts().filter(account => account.email !== profile.email);
      localStorage.setItem("roamlyLocalAccounts", JSON.stringify([...accounts, profile]));
      saveAndEnter(profile.email, remember);
    }).catch(function (error) {
      showMessage(error.message, true);
    }).finally(function () {
      if (!document.body.classList.contains("is-taking-off")) {
        submitButton.disabled = false;
        quickCards.forEach(card => { card.disabled = false; });
      }
    });
  }
}
function initAuthSession() {
  var serverHeader = document.querySelector(".site-header[data-session-identity]");
  var email = serverHeader ? serverHeader.dataset.sessionIdentity : sessionStorage.getItem("roamlySignedInEmail") || localStorage.getItem("roamlySignedInEmail");
  var guestActions = document.getElementById("guestActions");
  var loggedActions = document.getElementById("loggedActions");
  var localAccounts = [];
  try { localAccounts = JSON.parse(localStorage.getItem("roamlyLocalAccounts") || "[]"); } catch (error) {}
  var savedAccount = localAccounts.find(function (account) { return account.email === email; });
  if (!serverHeader && savedAccount && (savedAccount.suspended || !(["admin", "traveler", "host"].includes(savedAccount.role) || ((savedAccount.role === "supplier" && savedAccount.supplierStatus) || (savedAccount.role === "agency" && savedAccount.agencyStatus))))) email = "";
  var savedProfile = {};
  try { savedProfile = JSON.parse(localStorage.getItem("roamlyUserProfile:" + email) || "{}"); } catch (error) {}
  var name = savedProfile.fullName || (savedAccount ? savedAccount.name : (email && email.toLowerCase().endsWith("@roamly.com") ? "Nada Alawneh" : (email ? email.split("@")[0] : "")));

  if (guestActions && loggedActions) {
    guestActions.style.display = email ? "none" : "flex";
    loggedActions.style.display = email ? "inline-block" : "none";
  }
  if (!email) return;

  var toggle = document.getElementById("userMenuToggle");
  var wrap = toggle ? toggle.closest(".user-menu-wrap") : null;
  var accountLinks = wrap && wrap.querySelector(".user-dropdown__list");
  if (!serverHeader && email && accountLinks && ["supplier","agency","admin","host"].includes(savedAccount?.role)) {
    const paths = { supplier:"../supplierDashboard/index.html", agency:"../agencyDashboard/index.html", admin:"../adminDashboard/overview", host:"../hosting/overview" };
    for (const link of accountLinks.querySelectorAll('a[href="profile.html"], a[href="itineraries.html"], a[href="settings.html"]')) link.closest("li")?.remove();
    const item = document.createElement("li");
    const link = document.createElement("a");
    link.href = paths[savedAccount.role];
    link.textContent = "My dashboard";
    item.append(link);
    accountLinks.prepend(item);
  }
  if (!serverHeader && email && (!savedAccount || savedAccount.role === "traveler") && accountLinks) {
    var friends = document.createElement("li");
    var friendsLink = document.createElement("a");
    friendsLink.href = "../travelerDashboard/profile.html?view=friends";
    friendsLink.innerHTML = '<i class="fa-solid fa-user-group" aria-hidden="true"></i> <span data-i18n="myFriends">My friends</span>';
    friends.append(friendsLink);
    accountLinks.insertBefore(friends, accountLinks.children[2] || null);
    var supplierChats = document.createElement("li");
    var supplierChatsLink = document.createElement("a");
    supplierChatsLink.href = "../travelerDashboard/adventure-marketplace.html?view=chats";
    supplierChatsLink.innerHTML = '<i class="fa-regular fa-comments" aria-hidden="true"></i> <span>Supplier conversations</span>';
    supplierChats.append(supplierChatsLink);
    friends.after(supplierChats);
    const officeChats = document.createElement("li");
    const officeLink = document.createElement("a");
    officeLink.href = "../agencyDashboard/packages.html#requests";
    officeLink.textContent = "Travel office bookings and messages";
    officeChats.append(officeLink);
    supplierChats.after(officeChats);
  }
  if (toggle && wrap) {
    toggle.addEventListener("click", function () {
      var isOpen = wrap.classList.toggle("is-open");
      toggle.setAttribute("aria-expanded", String(isOpen));
    });
    document.addEventListener("click", function (event) {
      if (!wrap.contains(event.target)) {
        wrap.classList.remove("is-open");
        toggle.setAttribute("aria-expanded", "false");
      }
    });
  }

  var logout = document.getElementById("logoutBtn");
  if (logout) {
    logout.addEventListener("click", function () {
      sessionStorage.removeItem("roamlySignedInEmail");
      localStorage.removeItem("roamlySignedInEmail");
      var brand = document.querySelector(".site-header .brand");
      window.location.href = brand ? brand.href : "index.html";
    });
  }
}

function initCountdown() {
  var root = document.querySelector("[data-countdown]");
  if (root === null) return;
  var remainingSeconds = parseInt(root.getAttribute("data-countdown"), 10);
  var hoursEl = root.querySelector('[data-unit="h"]');
  var minutesEl = root.querySelector('[data-unit="m"]');
  var secondsEl = root.querySelector('[data-unit="s"]');

  function padWithZero(number) {
    var str = String(number);
    return (str.length < 2) ? "0" + str : str;
  }

  function updateDisplay() {
    var hours = Math.floor(remainingSeconds / 3600);
    var minutes = Math.floor((remainingSeconds % 3600) / 60);
    var seconds = remainingSeconds % 60;
    if (hoursEl !== null) { hoursEl.textContent = padWithZero(hours); }
    if (minutesEl !== null) { minutesEl.textContent = padWithZero(minutes); }
    if (secondsEl !== null) { secondsEl.textContent = padWithZero(seconds); }
  }

  updateDisplay();
  var timerId = setInterval(function () {
    remainingSeconds--;
    if (remainingSeconds < 0) { remainingSeconds = 0; }
    updateDisplay();
    if (remainingSeconds === 0) { clearInterval(timerId); }
  }, 1000);
}

function initChat() {
  var form = document.querySelector("[data-chat-form]");
  var log = document.querySelector("[data-chat-log]");
  if (form === null || log === null) return;

  function addMessage(text, isMine) {
    var bubble = document.createElement("p");
    bubble.className = isMine ? "bubble bubble--me" : "bubble";
    bubble.textContent = text;
    log.appendChild(bubble);
    log.scrollTop = log.scrollHeight;
  }

  form.addEventListener("submit", function (event) {
    event.preventDefault();
    var input = form.elements.namedItem("message");
    var text = input.value.trim();
    if (text === "") return;
    addMessage(text, true);
    input.value = "";
    setTimeout(function () {
      addMessage("Thanks! A Roamly concierge is looking into this and will reply here shortly.", false);
    }, 700);
  });
}

/* ==========================================================================
   Flight Journey System (Sine Wave + Hero & Footer Bounds)
   ========================================================================== */
function initFlightJourney() {
  var plane = document.getElementById("flightPlane");
  var pathBase = document.getElementById("flightPathBase");
  var pathActive = document.getElementById("flightPathActive");
  var hudTerminal = document.getElementById("hudTerminal");
  var svg = document.getElementById("flightSkySvg");
  var mainEl = document.getElementById("main");
  var footerEl = document.querySelector("footer, .site-footer, .footer");

  if (plane === null || pathBase === null || pathActive === null || svg === null) {
    return;
  }

  var svgNs = "http://www.w3.org/2000/svg";
  var defs = svg.querySelector("defs");
  if (defs === null) {
    defs = document.createElementNS(svgNs, "defs");
    svg.insertBefore(defs, svg.firstChild);
  }

  var baseGrad = document.getElementById("flightBaseGrad");
  if (baseGrad === null) {
    baseGrad = document.createElementNS(svgNs, "linearGradient");
    baseGrad.setAttribute("id", "flightBaseGrad");
    baseGrad.setAttribute("gradientUnits", "userSpaceOnUse");
    baseGrad.setAttribute("x1", "0");
    baseGrad.setAttribute("x2", "0");
    defs.appendChild(baseGrad);
  }

  var activeGrad = document.getElementById("flightActiveGrad");
  if (activeGrad === null) {
    activeGrad = document.createElementNS(svgNs, "linearGradient");
    activeGrad.setAttribute("id", "flightActiveGrad");
    activeGrad.setAttribute("gradientUnits", "userSpaceOnUse");
    activeGrad.setAttribute("x1", "0");
    activeGrad.setAttribute("x2", "0");
    defs.appendChild(activeGrad);
  }

  var gateLabels = [
    "GATE 01: TAKEOFF - CLOUD RUNWAY",
    "GATE 02: TOP DESTINATIONS",
    "GATE 03: AIR CONCIERGE HUB",
    "GATE 04: PROMO ESCAPES",
    "GATE 05: PASSENGER TERMINAL",
    "GATE 06: ADVENTURE BOARDING",
    "FINAL DESTINATION: ROAMLY TERMINAL"
  ];

  var pathTotalLength = 0;
  var waypoints = [];
  var sectionZones = [];

  function isSectionDark(el) {
    var tag = el.tagName ? el.tagName.toLowerCase() : "";
    if (tag === "footer" || el.classList.contains("site-footer") || el.classList.contains("footer") || el.classList.contains("why") || el.classList.contains("reviews") || el.classList.contains("hero-video-section")) {
      return true;
    }
    return false;
  }

  function addGradStop(grad, offsetPercent, color) {
    var stop = document.createElementNS(svgNs, "stop");
    stop.setAttribute("offset", offsetPercent + "%");
    stop.setAttribute("stop-color", color);
    grad.appendChild(stop);
  }

  function getAllPageSections() {
    var list = [];
    if (mainEl !== null) {
      var mainChildren = mainEl.children;
      for (var m = 0; m < mainChildren.length; m++) {
        var child = mainChildren[m];
        if (!child.classList.contains("flight-journey-tracker") && !child.classList.contains("search-wrap") && child.offsetHeight > 120) {
          list.push(child);
        }
      }
    }
    if (footerEl !== null && list.indexOf(footerEl) === -1 && footerEl.offsetHeight > 100) {
      list.push(footerEl);
    }
    return list;
  }

  function calculateFlightPath() {
    var scrollY = window.scrollY;
    var mainTop = 0;
    if (mainEl !== null) {
      mainTop = mainEl.getBoundingClientRect().top + scrollY;
    }

    var sections = getAllPageSections();
    if (sections.length < 2) { return; }

    var lastSec = sections[sections.length - 1];
    var totalHeight = 0;
    if (footerEl !== null) {
      var footerRect = footerEl.getBoundingClientRect();
      totalHeight = footerRect.top + scrollY - mainTop;
    } else {
      var lastRect = lastSec.getBoundingClientRect();
      totalHeight = (lastRect.top + scrollY - mainTop) + lastRect.height;
    }

    svg.style.height = totalHeight + "px";
    if (svg.parentElement !== null) { svg.parentElement.style.height = totalHeight + "px"; }

    waypoints = [];
    sectionZones = [];

    for (var i = 0; i < sections.length; i++) {
      var sec = sections[i];
      var rect = sec.getBoundingClientRect();
      var secTop = rect.top + scrollY - mainTop;
      var secBottom = secTop + rect.height;
      var dark = isSectionDark(sec);
      var label = gateLabels[i] || ("GATE 0" + (i + 1) + ": TERMINAL");
      if (i === sections.length - 1) { label = "FINAL DESTINATION: LANDING"; }
      sectionZones.push({ top: secTop, bottom: secBottom, dark: dark, label: label, el: sec });
    }

    baseGrad.setAttribute("y1", "0");
    baseGrad.setAttribute("y2", String(totalHeight));
    activeGrad.setAttribute("y1", "0");
    activeGrad.setAttribute("y2", String(totalHeight));

    while (baseGrad.firstChild) { baseGrad.removeChild(baseGrad.firstChild); }
    while (activeGrad.firstChild) { activeGrad.removeChild(activeGrad.firstChild); }

    for (var z = 0; z < sectionZones.length; z++) {
      var zone = sectionZones[z];
      var startPct = Math.max(0, Math.min(100, (zone.top / totalHeight) * 100));
      var endPct = Math.max(0, Math.min(100, (zone.bottom / totalHeight) * 100));
      var softGrayColor = "rgba(100, 116, 139, 0.75)";

      addGradStop(baseGrad, startPct.toFixed(2), softGrayColor);
      addGradStop(baseGrad, endPct.toFixed(2), softGrayColor);
      addGradStop(activeGrad, startPct.toFixed(2), softGrayColor);
      addGradStop(activeGrad, endPct.toFixed(2), softGrayColor);
    }

    var dString = "";
    var totalPoints = 100;
    var screenW = window.innerWidth;
    
    var leftMargin = Math.max(24, screenW * 0.04);
    var rightMargin = screenW - leftMargin;
    var waveWidth = (rightMargin - leftMargin) / 2;
    var midEdge = (leftMargin + rightMargin) / 2;

    var heroSec = document.querySelector(".hero-video-section");
    var heroRect = heroSec ? heroSec.getBoundingClientRect() : null;
    var startY = heroRect ? (heroRect.top + window.scrollY - mainTop) + (heroRect.height * 0.55) : 300;

    for (var p = 0; p <= totalPoints; p++) {
      var t = p / totalPoints;
      var currentY = startY + (t * (totalHeight - startY));
      if (currentY > totalHeight) { currentY = totalHeight; }

      var currentX = midEdge + Math.cos(t * Math.PI * 4) * waveWidth;

      if (p === 0) {
        dString = "M " + rightMargin + " " + startY;
      } else {
        dString = dString + " L " + currentX + " " + currentY;
      }
    }

    waypoints.push({ x: rightMargin, y: startY });
    waypoints.push({ x: leftMargin, y: totalHeight });

    pathBase.setAttribute("d", dString);
    pathActive.setAttribute("d", dString);

    pathTotalLength = pathBase.getTotalLength();
    pathActive.style.strokeDasharray = "8 10";

    updateFlight();
  }

  function getLengthAtY(targetY) {
    var low = 0;
    var high = pathTotalLength;
    for (var iter = 0; iter < 15; iter++) {
      var mid = (low + high) / 2;
      var pt = pathBase.getPointAtLength(mid);
      if (pt.y < targetY) { low = mid; } else { high = mid; }
    }
    return (low + high) / 2;
  }

  function updateFlight() {
    if (pathTotalLength === 0 || waypoints.length < 2) { return; }

    var currentScroll = window.scrollY;
    var mainTop = 0;
    if (mainEl !== null) { mainTop = mainEl.getBoundingClientRect().top + currentScroll; }

    var startY = waypoints[0].y;
    var endY = waypoints[waypoints.length - 1].y;
    var maxScroll = document.documentElement.scrollHeight - window.innerHeight;
    if (maxScroll <= 0) { maxScroll = 1; }

    var progress = currentScroll / maxScroll;
    if (progress < 0) { progress = 0; }
    if (progress > 1) { progress = 1; }

    var viewportTargetY = (currentScroll - mainTop) + (window.innerHeight * (0.38 + progress * 0.35));
    if (viewportTargetY < startY) { viewportTargetY = startY; }
    if (viewportTargetY > endY) { viewportTargetY = endY; }

    var currentLen = getLengthAtY(viewportTargetY);
    var pt = pathBase.getPointAtLength(currentLen);
    var nextLen = Math.min(currentLen + 8, pathTotalLength);
    var nextPt = pathBase.getPointAtLength(nextLen);

    var angleRad = Math.atan2(nextPt.y - pt.y, nextPt.x - pt.x);
    var angleDeg = (angleRad * 180 / Math.PI) + 90;

    var screenX = pt.x;
    var screenY = (pt.y + mainTop) - currentScroll;

    plane.style.transform = "translate3d(" + screenX + "px, " + screenY + "px, 0) rotate(" + angleDeg + "deg)";

    pathActive.style.strokeDasharray = "8 10";
    var dashOffset = Math.max(0, pathTotalLength - currentLen);
    pathActive.style.strokeDashoffset = dashOffset;

    var currentGate = sectionZones.length > 0 ? sectionZones[0].label : "";
    for (var k = 0; k < sectionZones.length; k++) {
      var zone = sectionZones[k];
      if (pt.y >= zone.top && pt.y <= zone.bottom) {
        currentGate = zone.label;
        break;
      } else if (pt.y > zone.bottom) {
        currentGate = zone.label;
      }
    }

    if (footerEl !== null && footerEl.getBoundingClientRect().top <= window.innerHeight) {
      currentGate = "GATE 07: LANDING";
    }

    if (hudTerminal !== null && hudTerminal.textContent !== currentGate) {
      hudTerminal.textContent = currentGate;
    }
  }

  window.addEventListener("scroll", updateFlight);
  window.addEventListener("resize", calculateFlightPath);
  window.addEventListener("load", calculateFlightPath);
  setTimeout(calculateFlightPath, 350);
}

// Initialize shared page features.
function initAboutStory() {
  var revealItems = document.querySelectorAll(".about-reveal");
  if (!revealItems.length) return;

  var reduceMotion = window.matchMedia && window.matchMedia("(prefers-reduced-motion: reduce)").matches;
  if (!("IntersectionObserver" in window) || reduceMotion) {
    revealItems.forEach(function(item) { item.classList.add("is-visible"); });
    return;
  }

  document.body.classList.add("about-motion-ready");
  var observer = new IntersectionObserver(function(entries) {
    entries.forEach(function(entry) {
      if (!entry.isIntersecting) return;
      entry.target.classList.add("is-visible");
      observer.unobserve(entry.target);
    });
  }, { rootMargin: "0px 0px -36px 0px", threshold: 0.12 });

  revealItems.forEach(function(item) { observer.observe(item); });
}

function initTermsNavigation() {
  var toc = document.querySelector(".terms-toc");
  if (!toc) return;

  var links = Array.from(toc.querySelectorAll('a[href^="#"]'));
  var sections = links.map(function(link) {
    return document.getElementById(decodeURIComponent(link.hash.slice(1)));
  }).filter(Boolean);
  if (!sections.length) return;

  function setActive(sectionId) {
    links.forEach(function(link) {
      var active = link.hash === "#" + sectionId;
      link.classList.toggle("is-active", active);
      if (active) link.setAttribute("aria-current", "location");
      else link.removeAttribute("aria-current");
    });
  }

  links.forEach(function(link) {
    link.addEventListener("click", function(event) {
      var section = document.getElementById(decodeURIComponent(link.hash.slice(1)));
      if (!section) return;
      event.preventDefault();
      var reduceMotion = window.matchMedia && window.matchMedia("(prefers-reduced-motion: reduce)").matches;
      section.scrollIntoView({ behavior: reduceMotion ? "auto" : "smooth", block: "start" });
      history.replaceState(null, "", link.hash);
      setActive(section.id);
    });
  });

  if ("IntersectionObserver" in window) {
    var observer = new IntersectionObserver(function(entries) {
      var visible = entries.filter(function(entry) { return entry.isIntersecting; });
      if (!visible.length) return;
      visible.sort(function(a, b) { return a.boundingClientRect.top - b.boundingClientRect.top; });
      setActive(visible[0].target.id);
    }, { rootMargin: "-18% 0px -68% 0px", threshold: 0 });
    sections.forEach(function(section) { observer.observe(section); });
  }

  var initialSection = location.hash && document.getElementById(decodeURIComponent(location.hash.slice(1)));
  setActive(initialSection && sections.indexOf(initialSection) !== -1 ? initialSection.id : sections[0].id);
}

initAboutStory();
initTermsNavigation();
document.querySelectorAll(".site-header .rx-tourism").forEach(function (menu) {
  document.addEventListener("click", function (event) {
    if (menu.open && !menu.contains(event.target)) menu.open = false;
  });
  document.addEventListener("keydown", function (event) {
    if (event.key !== "Escape" || !menu.open) return;
    var restoreFocus = menu.contains(document.activeElement);
    menu.open = false;
    if (restoreFocus) menu.querySelector("summary").focus();
  });
});

initMenu();
initDialogs();
initWelcomeFilm();
initCurrencySelector();
initDestinationAutocomplete("destinationSearch", "destinationSuggestions", "destinationToggle");
initDestinationAutocomplete("originSearch", "originSuggestions", "originToggle");
initPlanner();
initPlannerPayment();
initItineraries();
initDestinationFilter();
initCountdown();
initChat();
initFlightJourney();
initTripConfirmation();
initSignInJourney();
initAuthSession();
initUserSettings();

/* ==========================================================================
   8. Global Draggable AI Captain Chatbot Widget (All Pages)
   ========================================================================== */
if (!document.body.classList.contains("no-concierge") && !document.querySelector('script[src$="/concierge.js"]')) {
  const conciergeScript = document.createElement("script");
  conciergeScript.src = "/shared/js/concierge.js";
  document.head.appendChild(conciergeScript);
}

/* User profile page behavior */
(function () {
  var page = document.querySelector("[data-profile-page]");
  if (!page) return;

  var email = (sessionStorage.getItem("roamlySignedInEmail") || localStorage.getItem("roamlySignedInEmail") || "").toLowerCase();
  if (!email) {
    var wantsFriends = new URLSearchParams(location.search).get("view") === "friends";
    window.location.replace(wantsFriends
      ? "sign-in.html?next=" + encodeURIComponent("profile.html?view=friends")
      : "sign-in.html");
    return;
  }

  var profileKey = "roamlyUserProfile:" + email;
  var profile = {};
  var accounts = [];
  try { profile = JSON.parse(localStorage.getItem(profileKey) || "{}"); } catch (error) { profile = {}; }
  try { accounts = JSON.parse(localStorage.getItem("roamlyLocalAccounts") || "[]"); } catch (error) { accounts = []; }

  function readAccounts() {
    try { return JSON.parse(localStorage.getItem("roamlyLocalAccounts") || "[]"); }
    catch (error) { return []; }
  }

  function getAccount() {
    return accounts.find(function (account) { return account.email === email; });
  }

  function displayName() {
    var account = getAccount();
    return profile.fullName || (account && account.name) || (email.endsWith("@roamly.com") ? "Nada Alawneh" : email.split("@")[0]);
  }

  function saveProfile() {
    localStorage.setItem(profileKey, JSON.stringify(profile));
    accounts = readAccounts();
    var account = getAccount();
    if (account && profile.fullName) {
      account.name = profile.fullName;
      localStorage.setItem("roamlyLocalAccounts", JSON.stringify(accounts));
    }
    renderIdentity();
    updateCompletion();
  }

  function renderIdentity() {
    var name = displayName();
    var emailInput = page.querySelector('[name="email"]');
    page.querySelectorAll("[data-profile-name]").forEach(function (element) { element.textContent = name; });
    page.querySelectorAll("[data-profile-email]").forEach(function (element) { element.textContent = email; });
    page.querySelectorAll("[data-profile-initials]").forEach(function (element) { element.textContent = name.trim().charAt(0).toUpperCase() || "R"; });
    if (emailInput) emailInput.value = email;
    document.querySelectorAll(".user-name").forEach(function (element) { element.textContent = name; });
    document.querySelectorAll(".user-dropdown__email").forEach(function (element) { element.textContent = email; });
    document.querySelectorAll(".user-avatar").forEach(function (element) {
      if (profile.avatar) {
        element.textContent = "";
        element.style.backgroundImage = "url(\"" + profile.avatar + "\")";
        element.style.backgroundSize = "cover";
        element.style.backgroundPosition = "center";
      } else {
        element.style.backgroundImage = "";
        element.textContent = name.trim().charAt(0).toUpperCase() || "R";
      }
    });
    var avatar = page.querySelector("[data-profile-avatar]");
    if (avatar) {
      avatar.style.backgroundImage = profile.avatar ? "url(\"" + profile.avatar + "\")" : "";
      avatar.querySelector("[data-profile-initials]").hidden = Boolean(profile.avatar);
    }
  }

  function updateCompletion() {
    var checkpoints = [profile.fullName || displayName(), email, profile.phone, profile.country];
    var completed = checkpoints.filter(Boolean).length;
    var percent = Math.round(completed / checkpoints.length * 100);
    var label = page.querySelector("[data-profile-completion-text]");
    var bar = page.querySelector("[data-profile-progress]");
    if (label) label.textContent = percent + "%";
    if (bar) bar.style.width = percent + "%";
  }

  function setFeedback(element, message, isError) {
    if (!element) return;
    element.textContent = message;
    element.classList.toggle("is-error", Boolean(isError));
  }

  function fillPersonalForm() {
    var form = page.querySelector("[data-personal-form]");
    form.elements.fullName.value = displayName();
    form.elements.phone.value = profile.phone || "";
    form.elements.country.value = profile.country || "";
  }

  function hashPassword(value) {
    if (!window.crypto || !window.crypto.subtle || !window.TextEncoder) {
      return Promise.reject(new Error("Password updates need a secure local server (localhost) or HTTPS."));
    }
    return window.crypto.subtle.digest("SHA-256", new TextEncoder().encode(value)).then(function (digest) {
      return Array.from(new Uint8Array(digest)).map(function (byte) { return byte.toString(16).padStart(2, "0"); }).join("");
    });
  }

  function resizeImage(file) {
    return new Promise(function (resolve, reject) {
      var reader = new FileReader();
      reader.onerror = reject;
      reader.onload = function () {
        var image = new Image();
        image.onerror = reject;
        image.onload = function () {
          var canvas = document.createElement("canvas");
          var scale = Math.min(1, 320 / Math.max(image.width, image.height));
          canvas.width = Math.round(image.width * scale);
          canvas.height = Math.round(image.height * scale);
          canvas.getContext("2d").drawImage(image, 0, 0, canvas.width, canvas.height);
          resolve(canvas.toDataURL("image/jpeg", .84));
        };
        image.src = reader.result;
      };
      reader.readAsDataURL(file);
    });
  }

  fillPersonalForm();
  renderIdentity();
  updateCompletion();

  page.querySelector("[data-personal-form]").addEventListener("submit", function (event) {
    event.preventDefault();
    var form = event.currentTarget;
    profile.fullName = form.elements.fullName.value.trim();
    profile.phone = form.elements.phone.value.trim();
    profile.country = form.elements.country.value.trim();
    saveProfile();
    setFeedback(page.querySelector("[data-personal-feedback]"), "Your details are saved.", false);
  });

  page.querySelector("[data-profile-photo]").addEventListener("change", function (event) {
    var file = event.currentTarget.files && event.currentTarget.files[0];
    if (!file) return;
    if (!file.type.startsWith("image/")) return;
    resizeImage(file).then(function (imageData) {
      profile.avatar = imageData;
      saveProfile();
    }).catch(function () {
      setFeedback(page.querySelector("[data-personal-feedback]"), "That photo could not be loaded. Try another image.", true);
    });
  });

  page.querySelector("[data-remove-photo]").addEventListener("click", function () {
    delete profile.avatar;
    saveProfile();
    page.querySelector("[data-profile-photo]").value = "";
  });

  var passwordDialog = page.querySelector("[data-password-dialog]");
  var passwordForm = page.querySelector("[data-password-form]");
  page.querySelector("[data-open-password]").addEventListener("click", function () {
    passwordDialog.showModal();
    passwordForm.elements.currentPassword.focus();
  });
  page.querySelector("[data-close-password]").addEventListener("click", function () { passwordDialog.close(); });
  passwordDialog.addEventListener("click", function (event) {
    if (event.target === passwordDialog) passwordDialog.close();
  });
  passwordDialog.addEventListener("close", function () {
    passwordForm.reset();
    setFeedback(page.querySelector("[data-password-feedback]"), "", false);
  });

  passwordForm.addEventListener("submit", function (event) {
    event.preventDefault();
    var form = event.currentTarget;
    var current = form.elements.currentPassword.value;
    var next = form.elements.newPassword.value;
    var confirm = form.elements.confirmPassword.value;
    var feedback = page.querySelector("[data-password-feedback]");
    if (next !== confirm) {
      setFeedback(feedback, "The new passwords do not match.", true);
      form.elements.confirmPassword.focus();
      return;
    }
    if (current === next) {
      setFeedback(feedback, "Choose a new password different from your current one.", true);
      return;
    }
    var account = getAccount();
    if (!account) {
      setFeedback(feedback, "We could not find this account.", true);
      return;
    }
    var existingHash = account.passwordHash;
    var verify = existingHash
      ? hashPassword(current).then(function (hash) { return hash === existingHash; })
      : Promise.resolve(false);
    verify.then(function (valid) {
      if (!valid) {
        setFeedback(feedback, "Your current password is not correct.", true);
        return null;
      }
      return hashPassword(next).then(function (nextHash) {
        accounts = readAccounts();
        var currentAccount = getAccount();
        if (!currentAccount) throw new Error("We could not find this account.");
        currentAccount.passwordHash = nextHash;
        localStorage.setItem("roamlyLocalAccounts", JSON.stringify(accounts));
        form.reset();
        setFeedback(feedback, "Your password has been updated.", false);
        window.setTimeout(function () { passwordDialog.close(); }, 1100);
      });
    }).catch(function (error) {
      setFeedback(feedback, error.message || "We could not update your password. Please try again.", true);
    });
  });
})();
