(function () {
  "use strict";
  const P = window.RoamlyPlatform,
    A = window.RoamlyAgency;
  const get = (id) => document.getElementById(id);
  const h = A.escape;
  const catalog = get("packages"),
    requests = get("requests"),
    feedback = get("catalog-status"),
    checkout = get("checkout");
  const params = new URLSearchParams(location.search);
  function signInForPackage(packageId) {
    const resume = new URLSearchParams(location.search);
    resume.set("package", packageId);
    return "../travelerDashboard/sign-in.html?next=" +
      encodeURIComponent("../agencyDashboard/packages.html?" + resume);
  }
  const preferredInterests = (params.get("interests") || params.get("style") || "").split("|");
  const preferredParty = Math.min(100, Math.max(1, Math.floor(Number(params.get("travelers"))) || 1));
  const preferredPlace = (params.get("destination") || "").replace(/,\s*Jordan$/i, "").toLowerCase();
  function relevance(row) {
    const matchingInterests = A.packageInterests(row).filter((id) =>
      preferredInterests.includes(A.interests[id]),
    ).length;
    return (
      matchingInterests +
      Number(Boolean(preferredPlace && String(row.destination).toLowerCase().includes(preferredPlace)))
    );
  }
  const detail = (label, value) => "<div><dt>" + label + "</dt><dd>" + h(value) + "</dd></div>";
  function tripDetails(details, expanded = false) {
    return (
      '<dl class="agency-trip-details">' +
      detail("Dates", [details.startDate, details.endDate].filter(Boolean).join(" to ")) +
      detail("Meeting point", details.pickup) +
      detail("End point", details.dropoff) +
      detail("Accommodation", A.accommodationText(details.accommodation)) +
      (expanded
        ? detail("Day-by-day itinerary", details.itinerary) +
          detail("Included", details.included) +
          (details.exclusions ? detail("Excluded", details.exclusions) : "")
        : "") +
      detail("Cancellation terms", details.cancellation) +
      "</dl>"
    );
  }
  for (const [id, label] of Object.entries(A.interests)) get("interest").add(new Option(label, id));
  let mediaDisposers = [];
  function renderCatalog() {
    mediaDisposers.forEach((dispose) => dispose());
    mediaDisposers = [];
    const traveler = P.account();
    const offices = new Map(P.read("roamlyLocalAccounts", []).map((row) => [row.id, row.businessName]));
    const query = get("search").value.trim().toLowerCase();
    const origin = get("origin").value;
    const interest = get("interest").value;
    const agency = params.get("agencyId");
    const packages = A.catalog()
      .filter(
        (row) =>
          (!agency || row.agencyId === agency) &&
          (!origin || row.audience === "both" || row.audience === origin) &&
          (!interest || A.packageInterests(row).includes(interest)) &&
          [
            row.title,
            row.destination,
            ...A.packageInterests(row).map((id) => A.interests[id]),
            offices.get(row.agencyId),
          ]
            .join(" ")
            .toLowerCase()
            .includes(query),
      )
      .sort((first, second) => relevance(second) - relevance(first));
    catalog.innerHTML = packages.length
      ? packages
          .map(
            (row) =>
              '<details class="agency-package"><summary>' +
              h(row.title) +
              " · " +
              A.money(row.priceCents) +
              " / person" +
              ' <span class="agency-package-interests">' +
              A.packageInterests(row)
                .map((id) => '<span class="agency-tag">' + h(A.interests[id]) + "</span>")
                .join("") +
              "</span></summary>" +
              (row.media?.length
                ? '<div class="agency-media-grid" data-package-gallery="' + h(row.id) + '"></div>'
                : "") +
              "<p>" +
              h(offices.get(row.agencyId)) +
              " · " +
              h(row.destination) +
              "</p>" +
              tripDetails(row, true) +
              window.RoamlyCooking.card(row.hostedCooking) +
              (traveler?.role === "traveler"
                ? '<form class="agency-request-form" data-package="' +
                  h(row.id) +
                  '"><label>Travelers<input name="party" type="number" min="1" max="' +
                  row.capacity +
                  '" value="' +
                  (preferredParty <= row.capacity ? preferredParty : 1) +
                  '" required></label><label>Where are you coming from?<select name="audience">' +
                  (row.audience !== "inbound"
                    ? '<option value="local"' +
                      (origin === "local" ? " selected" : "") +
                      ">Within Jordan</option>"
                    : "") +
                  (row.audience !== "local"
                    ? '<option value="inbound"' +
                      (origin === "inbound" ? " selected" : "") +
                      ">Outside Jordan</option>"
                    : "") +
                  '</select></label><button type="submit">Book package</button></form>' +
                  '<details class="agency-inquiry"><summary>Ask a question or request a change</summary><form class="agency-request-form" data-inquiry="' +
                  h(row.id) +
                  '"><label>Your message<textarea name="note" maxlength="500" placeholder="Ask about another hotel, no hotel, or a different activity" required></textarea></label><button type="submit">Send message</button></form></details>'
                : !traveler
                  ? '<a class="button" href="' + signInForPackage(row.id) + '">Sign in to book</a>'
                  : "") +
              "</details>",
          )
          .join("")
      : "<p>No published packages match your search.</p>";
    for (const gallery of catalog.querySelectorAll("[data-package-gallery]")) {
      const row = packages.find(({ id }) => id === gallery.dataset.packageGallery);
      mediaDisposers.push(window.RoamlyOfferMedia.attach(gallery, row.media));
    }
  }
  function renderRequests() {
    const traveler = P.account();
    const bookings =
      traveler?.role === "traveler"
        ? A.read("requests")
            .filter((row) => row.travelerEmail === traveler.email && row.status === "Paid")
            .reverse()
        : [];
    const threads =
      traveler?.role === "traveler"
        ? A.conversations().filter((row) => row.travelerEmail === traveler.email)
        : [];
    requests.innerHTML =
      (bookings.length
        ? "<h2>Your confirmed bookings</h2>" +
          bookings
            .map(
              (row) =>
                '<article class="agency-package"><h3>' +
                h(row.title) +
                "</h3><p>Confirmed · Paid · " +
                A.money(row.totalCents) +
                " · " +
                row.party +
                (row.party === 1 ? " traveler" : " travelers") +
                "</p>" +
                (row.details ? tripDetails(row.details, true) : "") +
                "</article>",
            )
            .join("")
        : "") +
      (threads.length
        ? "<h2>Your messages</h2>" +
          threads
            .map(
              (row) =>
                '<details class="agency-package"><summary>' +
                h(row.title) +
                "</summary>" +
                row.messages
                  .map((item) => "<p><strong>" + h(item.by) + "</strong> · " + h(item.text) + "</p>")
                  .join("") +
                renderCustomOffer(row, bookings) +
                '<form class="agency-request-form" data-reply="' +
                h(row.id) +
                '"><label>Your reply<textarea name="note" required maxlength="500"></textarea></label><button type="submit">Send message</button></form></details>',
            )
            .join("")
        : "");
  }
  function renderCustomOffer(thread, bookings) {
    const offer = thread.custom;
    if (!offer) return "";
    const booked = bookings.some((row) => row.packageId === thread.packageId);
    return (
      '<section class="agency-custom-offer"><h3>Custom offer</h3><p>' +
      h(offer.changes) +
      "</p><p><strong>" +
      A.money(offer.totalCents) +
      " total</strong> · " +
      offer.party +
      (offer.party === 1 ? " traveler" : " travelers") +
      "</p>" +
      tripDetails(offer.details, true) +
      (booked
        ? "<p>Departure already booked.</p>"
        : '<button type="button" data-book-custom="' + h(thread.id) + '">Review and book offer</button>') +
      "</section>"
    );
  }
  let pendingBooking = null;
  function openCheckout(packageId, party, audience, customId) {
    const { offer, totalCents, details, signature } = A.quote(packageId, party, audience, customId);
    pendingBooking = { packageId, party, audience, totalCents, customId, signature };
    checkout.returnValue = "";
    get("checkout-total").textContent =
      offer.title +
      " · " +
      party +
      (party === 1 ? " traveler" : " travelers") +
      " · " +
      A.money(totalCents) +
      " total";
    get("checkout-details").innerHTML = tripDetails(details);
    checkout.showModal();
  }
  requests.addEventListener("click", (event) => {
    const button = event.target.closest("[data-book-custom]");
    if (!button) return;
    const thread = A.conversations().find(
      (row) => row.id === button.dataset.bookCustom && row.travelerEmail === P.account()?.email,
    );
    if (!thread?.custom) return;
    try {
      openCheckout(thread.packageId, thread.custom.party, thread.custom.audience, thread.custom.id);
    } catch (error) {
      feedback.textContent = error.message;
    }
  });
  catalog.addEventListener("submit", (event) => {
    event.preventDefault();
    const form = event.target;
    try {
      if (form.dataset.inquiry) {
        A.message(form.dataset.inquiry, form.elements.note.value);
        form.reset();
        renderRequests();
        feedback.textContent = "Message sent to the travel agency.";
        return;
      }
      const packageId = form.dataset.package;
      const party = Number(form.elements.party.value),
        audience = form.elements.audience.value;
      openCheckout(packageId, party, audience);
    } catch (error) {
      feedback.textContent = error.message;
    }
  });
  requests.addEventListener("submit", (event) => {
    event.preventDefault();
    const threadId = event.target.dataset.reply;
    try {
      A.reply(threadId, event.target.elements.note.value);
      renderRequests();
      [...requests.querySelectorAll("[data-reply]")]
        .find((form) => form.dataset.reply === threadId)
        ?.closest("details")
        .setAttribute("open", "");
      feedback.textContent = "Message sent to the travel agency.";
    } catch (error) {
      feedback.textContent = error.message;
    }
  });
  checkout.addEventListener("close", () => {
    const terms = pendingBooking;
    pendingBooking = null;
    if (checkout.returnValue !== "pay" || !terms) return;
    try {
      const id = window.RoamlyOrderPayments.start("agency", terms);
      location.href = "../travelerDashboard/payment.html?order=" + encodeURIComponent(id);
    } catch (error) {
      feedback.textContent = error.message;
    }
  });
  get("search").addEventListener("input", renderCatalog);
  get("origin").addEventListener("change", renderCatalog);
  get("interest").addEventListener("change", renderCatalog);
  window.addEventListener("storage", () => {
    renderCatalog();
    renderRequests();
  });
  renderCatalog();
  renderRequests();
  if (P.account()?.role === "traveler" && params.has("package")) {
    const form = [...catalog.querySelectorAll("[data-package]")].find(
      node => node.dataset.package === params.get("package"),
    );
    if (form) {
      form.closest("details").open = true;
      form.elements.party.focus();
    } else {
      feedback.textContent = "This package is no longer available. Choose another package.";
    }
  }
})();
