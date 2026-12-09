(function () {
  "use strict";
  const P = window.RoamlyPlatform,
    A = window.RoamlyAgency;
  const account = P.account();
  if (account?.role !== "agency") {
    location.replace("../travelerDashboard/sign-in.html");
    return;
  }
  const get = (id) => document.getElementById(id);
  const h = A.escape;
  const view = get("view"),
    dialog = get("editor"),
    form = get("editor-form");
  const sections = [
    ["dashboard", "Dashboard", "chart-pie"],
    ["packages", "Jordan packages", "compass"],
    ["requests", "Traveler messages", "comments"],
    ["bookings", "Bookings", "calendar-check"],
    ["community", "Community mentions", "bell"],
  ];
  const audiences = {
    both: "Local & inbound",
    local: "From within Jordan",
    inbound: "Arriving from abroad",
  };
  let saveEditor;
  let packageWizard = null;
  let clearPackageMedia = () => {};
  dialog.addEventListener("close", () => {
    if (!dialog.open) clearPackageMedia();
  });
  const packageUrl = "packages.html";
  const office = () => P.account();
  const own = (key) => A.mine(key, account);
  const enabled = () => P.agencyHasAccess(office());
  function openEditor(title, fields, save, label = "Save", wizard = false) {
    packageWizard = null;
    dialog.classList.toggle("package-editor", wizard);
    form.noValidate = wizard;
    for (const id of ["package-progress", "package-editor-eyebrow", "package-step-count"])
      get(id).hidden = !wizard;
    get("package-back").hidden = get("package-next").hidden = true;
    get("editor-save").hidden = false;
    saveEditor = save;
    get("editor-title").textContent = title;
    get("fields").innerHTML = fields;
    get("editor-save").disabled = false;
    get("editor-save").textContent = label;
    get("editor-feedback").textContent = "";
    dialog.showModal();
  }
  function input(label, name, value, attrs = "required") {
    return "<label>" + label + '<input name="' + name + '" value="' + h(value) + '" ' + attrs + "></label>";
  }
  function textarea(label, name, value, required = true) {
    return (
      "<label>" +
      label +
      '<textarea name="' +
      name +
      '" maxlength="3000"' +
      (required ? " required" : "") +
      ">" +
      h(value) +
      "</textarea></label>"
    );
  }
  function select(label, name, choices, current) {
    return (
      "<label>" +
      label +
      '<select name="' +
      name +
      '">' +
      Object.entries(choices)
        .map(
          ([value, text]) =>
            '<option value="' +
            h(value) +
            '"' +
            (current === value ? " selected" : "") +
            ">" +
            h(text) +
            "</option>",
        )
        .join("") +
      "</select></label>"
    );
  }
  function columns(...fields) {
    return '<div class="agency-fields">' + fields.join("") + "</div>";
  }
  const fields = (data) => Object.fromEntries([...data].map(([name, value]) => [name, value.trim()]));
  const action = (label, cmd, id = "", primary = false) =>
    '<button type="button"' +
    (primary ? "" : ' class="secondary"') +
    ' data-action="' +
    cmd +
    '" data-id="' +
    h(id) +
    '">' +
    label +
    "</button>";
  const tag = (text) => '<span class="agency-tag">' + h(text) + "</span>";
  function directory(title, subtitle, add, headings, rows, tableClass = "") {
    view.innerHTML =
      '<section class="card agency-toolbar"><div class="bar"><div><h2>' +
      title +
      "</h2><p>" +
      subtitle +
      "</p></div>" +
      add +
      '</div><div class="employee-filters agency-table-search"><label class="employee-search"><span>Search ' +
      title.toLowerCase() +
      '</span><span class="employee-search-field"><i class="fa-solid fa-magnifying-glass" aria-hidden="true"></i><input type="search" id="agency-search" placeholder="Search ' +
      title.toLowerCase() +
      '"></span></label></div></section><section class="card agency-table ' +
      tableClass +
      '"><table aria-label="' +
      h(title) +
      '"><thead><tr>' +
      headings.map((label) => '<th scope="col">' + label + "</th>").join("") +
      "</tr></thead><tbody>" +
      rows
        .map(
          (cells) =>
            '<tr><th scope="row">' +
            cells[0] +
            "</th>" +
            cells
              .slice(1)
              .map(
                (cell, index) =>
                  '<td data-label="' + h(headings[index + 1]) + '"><div>' + cell + "</div></td>",
              )
              .join("") +
            "</tr>",
        )
        .join("") +
      '</tbody></table><p id="agency-no-results" role="status"' +
      (rows.length ? " hidden" : "") +
      ">No matching results.</p></section>";
    get("agency-search").addEventListener("input", (event) => {
      const query = event.target.value.trim().toLowerCase();
      const items = [...view.querySelectorAll("tbody tr")];
      items.forEach((row) => {
        row.hidden = !row.textContent.toLowerCase().includes(query);
      });
      get("agency-no-results").hidden = items.some((row) => !row.hidden);
    });
  }
  function interestChoices(legend, name, selected, hint = "") {
    return (
      '<fieldset class="agency-interest-picker"><legend>' +
      legend +
      "</legend>" +
      (hint ? "<p>" + hint + "</p>" : "") +
      '<div class="agency-interest-options">' +
      Object.entries(A.interests)
        .map(
          ([id, label]) =>
            '<label class="choice"><input type="checkbox" name="' +
            name +
            '" value="' +
            id +
            '"' +
            (selected.includes(id) ? " checked" : "") +
            "> <span>" +
            h(label) +
            "</span></label>",
        )
        .join("") +
      "</div></fieldset>"
    );
  }
  const cancellationTerms = [
    "Free cancellation up to 24 hours before departure.",
    "Free cancellation up to 48 hours before departure.",
    "Free cancellation up to 72 hours before departure.",
    "Non-refundable after booking.",
  ];
  function locationSelect(label, name, current = "", optional = false, extra = {}) {
    return (
      "<label>" +
      label +
      '<select name="' +
      name +
      '"' +
      (optional ? "" : " required") +
      ">" +
      '<option value=""' +
      (optional ? "" : " disabled") +
      (current ? "" : " selected") +
      ">" +
      (optional ? "None" : "Choose a location") +
      "</option>" +
      Object.entries(extra)
        .map(
          ([id, text]) =>
            '<option value="' +
            h(id) +
            '"' +
            (current === id ? " selected" : "") +
            ">" +
            h(text) +
            "</option>",
        )
        .join("") +
      window.RoamlyJordanLocations.map(
        ([group, , places]) =>
          '<optgroup label="' +
          h(group) +
          '">' +
          places
            .map(
              ([name, ar]) =>
                '<option value="' +
                h(name) +
                '"' +
                (current === name ? " selected" : "") +
                ">" +
                h(name) +
                " · " +
                h(ar) +
                "</option>",
            )
            .join("") +
          "</optgroup>",
      ).join("") +
      "</select></label>"
    );
  }
  function packageSection(title, content) {
    return '<section class="agency-package-section"><h3>' + title + "</h3>" + content + "</section>";
  }
  function stayFields(value) {
    const stay = value || {};
    return (
      select(
        "Accommodation",
        "stayMode",
        { "": "Choose an option", included: "Hotel or camp included", none: "No accommodation" },
        stay.mode || "",
      ) +
      '<div class="agency-stay-fields" data-stay-fields>' +
      input("Hotel or camp name", "stayName", stay.name, 'maxlength="120"') +
      columns(
        input("Nights", "stayNights", stay.nights, 'type="number" min="1" max="60"'),
        select("Room type", "stayRoom", { "": "Choose a room type", ...A.roomTypes }, stay.room || ""),
      ) +
      select(
        "Meals at the property",
        "stayMeals",
        { "": "Choose a meal plan", ...A.mealPlans },
        stay.meals || "",
      ) +
      "</div>"
    );
  }
  function connectStay() {
    const mode = form.elements.stayMode,
      fields = form.querySelector("[data-stay-fields]");
    mode.required = true;
    function sync() {
      fields.hidden = mode.value !== "included";
      for (const field of fields.querySelectorAll("input,select")) {
        field.disabled = fields.hidden;
        field.required = !fields.hidden;
      }
    }
    mode.addEventListener("change", sync);
    sync();
  }
  function customOfferEditor(thread) {
    const pkg = A.catalog().find((row) => row.id === thread.packageId && row.agencyId === account.id);
    if (!pkg) {
      get("feedback").textContent = "Publish the package before sending a custom offer.";
      return;
    }
    const custom = thread.custom,
      terms = custom?.details || pkg;
    const origins = Object.fromEntries(
      Object.entries({ local: audiences.local, inbound: audiences.inbound }).filter(
        ([id]) => pkg.audience === "both" || pkg.audience === id,
      ),
    );
    openEditor(
      "Send custom offer",
      "<p>" +
        h(thread.traveler) +
        " · " +
        h(pkg.title) +
        " · " +
        h(pkg.startDate) +
        "</p>" +
        packageSection(
          "Changes and final price",
          textarea("What changed?", "custom-changes", custom?.changes) +
            columns(
              input(
                "Travelers",
                "customParty",
                custom?.party || 1,
                'required type="number" min="1" max="' + pkg.capacity + '"',
              ),
              select("Traveler origin", "customAudience", origins, custom?.audience),
            ) +
            input(
              "Final total for the whole group (JOD)",
              "customTotal",
              custom ? custom.totalCents / 100 : "",
              'required type="number" min=".01" max="100000" step=".01"',
            ),
        ) +
        packageSection("Accommodation", stayFields(terms.accommodation)) +
        packageSection(
          "Final itinerary and inclusions",
          textarea("Day-by-day itinerary", "custom-itinerary", terms.itinerary) +
            textarea("Included", "custom-included", terms.included) +
            textarea("Excluded", "custom-exclusions", terms.exclusions, false),
        ),
      (data) => {
        A.draftCustomOffer(thread.id, data);
        renderMessages();
      },
      "Send offer",
    );
    connectStay();
  }
  const packageSteps = [
    ["Overview", "Introduce the trip", "Choose who the package is for and what they’ll experience."],
    ["Route & dates", "Plan the departure", "Add the stops, travel dates and where you’ll meet the group."],
    [
      "Stay & price",
      "Set what’s included",
      "Confirm the accommodation, final price and cancellation terms.",
    ],
    [
      "Itinerary & media",
      "Bring the trip to life",
      "Show what happens each day. Add photos or a short video.",
    ],
    ["Review", "Review your package", "Check what travelers will see before saving."],
  ];
  function startPackageWizard() {
    const body = get("fields");
    const [basics, route, stay, price, program] = [...body.children];
    packageWizard = {
      index: 0,
      steps: [[basics], [route], [stay, price], [program], []],
    };
    for (const [index, sections] of packageWizard.steps.entries()) {
      const panel = document.createElement("div");
      panel.className = "package-step";
      panel.innerHTML =
        '<header class="package-step-intro"><h3 tabindex="-1">' +
        packageSteps[index][1] +
        "</h3><p>" +
        packageSteps[index][2] +
        "</p></header>";
      panel.append(...sections);
      if (index === packageSteps.length - 1)
        panel.insertAdjacentHTML("beforeend", '<dl id="package-review" class="package-review"></dl>');
      packageWizard.steps[index] = panel;
      body.append(panel);
    }
    showPackageStep(0);
  }
  function showPackageStep(index, focus = false) {
    const wizard = packageWizard;
    wizard.index = index;
    const last = packageSteps.length - 1;
    wizard.steps.forEach((panel, position) => {
      panel.hidden = position !== index;
    });
    get("package-progress").innerHTML =
      "<ol>" +
      packageSteps
        .map(
          ([label], position) =>
            '<li><button type="button" data-package-step="' +
            position +
            '"' +
            (position === index ? ' aria-current="step"' : "") +
            '><span class="step-number">' +
            (position + 1) +
            "</span><span>" +
            h(label) +
            "</span></button></li>",
        )
        .join("") +
      "</ol>";
    get("package-step-count").textContent = "Step " + (index + 1) + " of " + packageSteps.length;
    get("package-back").hidden = index === 0;
    get("package-next").hidden = index === last;
    get("editor-save").hidden = index !== last;
    get("editor-feedback").textContent = "";
    get("fields").scrollTop = 0;
    if (index === last) {
      const data = new FormData(form);
      let accommodation = "";
      try {
        accommodation = A.accommodationText(A.accommodation(data));
      } catch {
        /* Stay can be completed later. */
      }
      const price = data.get("price"),
        capacity = data.get("capacity");
      const pairs = [
        ["Package", data.get("title").trim()],
        ["Dates", [data.get("startDate"), data.get("endDate")].filter(Boolean).join(" → ")],
        ["Destinations", data.getAll("destinationChoice").filter(Boolean).join(" · ")],
        ["Accommodation", accommodation],
        ["Price", price ? A.money(Math.round(Number(price) * 100)) + " / person" : ""],
        ["Capacity", capacity ? capacity + " travelers" : ""],
      ];
      get("package-review").innerHTML = pairs
        .map(([label, value]) => "<div><dt>" + label + "</dt><dd>" + h(value || "Not set") + "</dd></div>")
        .join("");
    }
    if (focus) wizard.steps[index].querySelector("h3").focus();
  }
  function validatePackageStep(index) {
    const step = packageWizard.steps[index];
    const invalid = [...step.querySelectorAll("input,select,textarea")].find(
      (field) => !field.disabled && !field.checkValidity(),
    );
    let issue = "";
    if (!invalid && index === 0) {
      if (!form.elements.title.value.trim()) issue = "Enter a package name.";
      else if (!step.querySelector('[name="interests"]:checked'))
        issue = "Choose at least one package interest.";
    }
    if (!invalid && index === 2) {
      const nights =
        (Date.parse(form.elements.endDate.value) - Date.parse(form.elements.startDate.value)) / 86400000;
      const stay = A.accommodation(new FormData(form));
      if (nights > 0 && stay.mode !== "included") issue = "Include accommodation in an overnight package.";
      else if (stay.mode === "included" && stay.nights !== nights)
        issue = "Include accommodation for each night of the package.";
      else if (!form.elements.included.value.trim()) issue = "Describe what is included.";
    }
    if (!invalid && index === 3 && !form.elements.itinerary.value.trim())
      issue = "Add a day-by-day itinerary.";
    if (!invalid && !issue) return true;
    if (packageWizard.index !== index) showPackageStep(index);
    if (invalid) invalid.reportValidity();
    else get("editor-feedback").textContent = issue;
    return false;
  }
  function movePackageStep(index) {
    if (!packageWizard || get("editor-save").disabled) return;
    showPackageStep(index, true);
  }
  get("package-next").addEventListener("click", () => movePackageStep(packageWizard.index + 1));
  get("package-back").addEventListener("click", () => movePackageStep(packageWizard.index - 1));
  get("package-progress").addEventListener("click", (event) => {
    const button = event.target.closest("[data-package-step]");
    if (button) movePackageStep(Number(button.dataset.packageStep));
  });
  function packageEditor(row = {}) {
    let media = [...(row.media || [])];
    const destinations =
      row.destinations ||
      String(row.destination || "")
        .split(" · ")
        .filter(Boolean);
    const stops = new Set(
      window.RoamlyJordanLocations.flatMap(([, , places]) => places.map(([name]) => name)),
    );
    const meeting = row.pickupChoice || (row.pickup && !stops.has(row.pickup) ? "custom" : row.pickup);
    const ending =
      row.dropoffChoice ||
      (row.dropoff && row.dropoff === row.pickup
        ? "same"
        : row.dropoff && !stops.has(row.dropoff)
          ? "custom"
          : row.dropoff);
    openEditor(
      row.id ? "Edit package" : "Add package",
      packageSection(
        "Package basics",
        input("Package name", "title", row.title, 'required maxlength="120"') +
          select("Traveler origin", "audience", audiences, row.audience) +
          interestChoices("Package interests", "interests", A.packageInterests(row)),
      ) +
        packageSection(
          "Route and dates",
          '<div id="agency-destinations">' +
            locationSelect(
              "Main destination",
              "destinationChoice",
              destinations[0],
              false,
              destinations[0] && !stops.has(destinations[0]) ? { [destinations[0]]: destinations[0] } : {},
            ) +
            destinations
              .slice(1)
              .map((place) =>
                locationSelect(
                  "Additional stop",
                  "destinationChoice",
                  place,
                  true,
                  !stops.has(place) ? { [place]: place } : {},
                ),
              )
              .join("") +
            "</div>" +
            '<button class="secondary agency-add-stop" type="button" id="agency-add-stop">+ Add a stop</button>' +
            columns(
              input(
                "Start date",
                "startDate",
                row.startDate,
                'required type="date" min="' + (row.startDate || A.today()) + '"',
              ),
              input("End date", "endDate", row.endDate, 'required type="date"'),
            ) +
            columns(
              locationSelect("Meeting point", "pickupChoice", meeting, false, {
                custom: "Other meeting point",
              }),
              locationSelect("End point", "dropoffChoice", ending, false, {
                same: "Same as meeting point",
                custom: "Other end point",
              }),
            ) +
            columns(
              input(
                "Meeting point details",
                "pickupNote",
                row.pickupNote ?? (meeting === "custom" ? row.pickup : ""),
                'maxlength="120"',
              ),
              input(
                "End point details",
                "dropoffNote",
                row.dropoffNote ?? (ending === "custom" ? row.dropoff : ""),
                'maxlength="120"',
              ),
            ),
        ) +
        packageSection(
          "Accommodation",
          stayFields(
            row.accommodation || (row.startDate && row.startDate === row.endDate ? { mode: "none" } : null),
          ),
        ) +
        packageSection(
          "Price and inclusions",
          columns(
            input("Capacity", "capacity", row.capacity, 'required type="number" min="1" max="500"'),
            input(
              "Price per person (JOD)",
              "price",
              row.priceCents ? row.priceCents / 100 : "",
              'required type="number" min=".01" step=".01" max="100000"',
            ),
          ) +
            '<details class="agency-hosted-option"><summary>Private cost estimate</summary><p class="muted">Use totals for the planned group. These costs are visible only in the office workspace.</p>' +
            columns(
              input("Hotel cost (JOD)", "hotelCost", row.hotelCost, 'type="number" min="0" step=".01"'),
              input(
                "Transport cost (JOD)",
                "transportCost",
                row.transportCost,
                'type="number" min="0" step=".01"',
              ),
            ) +
            input(
              "Other activity costs (JOD)",
              "activityCost",
              row.activityCost,
              'type="number" min="0" step=".01"',
            ) +
            '<p class="muted">Roamly takes 20% of the booking. Subtract the hotel, transport and activity costs from what the office receives to estimate earnings.</p></details>' +
            columns(
              textarea("Included", "included", row.included),
              textarea("Excluded", "exclusions", row.exclusions, false),
            ) +
            select(
              "Cancellation policy",
              "cancellationChoice",
              Object.fromEntries([
                ["", "Choose a policy"],
                ...cancellationTerms.map((term) => [term, term]),
                ["custom", "Custom policy"],
              ]),
              row.cancellation && !cancellationTerms.includes(row.cancellation)
                ? "custom"
                : row.cancellation,
            ) +
            textarea(
              "Custom cancellation terms",
              "cancellationText",
              row.cancellation && !cancellationTerms.includes(row.cancellation) ? row.cancellation : "",
              false,
            ),
        ) +
        packageSection(
          "Itinerary and media",
          textarea("Day-by-day itinerary", "itinerary", row.itinerary) +
            '<details class="roamly-ai-preview"><summary>AI itinerary assistant</summary><p>Draft the days from your destinations, dates and interests when AI is connected. You can build and edit the itinerary above.</p></details>' +
            '<details class="agency-hosted-option"' +
            (row.hostedCooking ? " open" : "") +
            "><summary>Add a hosted cooking experience</summary>" +
            window.RoamlyCooking.editor(row.hostedCooking) +
            "</details>" +
            '<label>Photos and videos (optional)<input id="agency-package-media" type="file" accept="image/jpeg,image/png,image/webp,video/mp4,video/webm" multiple></label>' +
            '<p class="muted agency-media-help">Up to 6 files. Photos up to 5 MB and videos up to 30 MB.</p><div id="agency-media-preview" class="agency-media-grid"></div><ul id="agency-media-files"></ul>',
        ) +
        "",
      async (data, stillCurrent) => {
        const values = fields(data);
        const accommodation = A.accommodation(data);
        const destinations = [...new Set(data.getAll("destinationChoice").filter(Boolean))];
        const pickup = values.pickupChoice === "custom" ? values.pickupNote : values.pickupChoice;
        const dropoff =
          values.dropoffChoice === "same"
            ? pickup
            : values.dropoffChoice === "custom"
              ? values.dropoffNote
              : values.dropoffChoice;
        const cancellation =
          values.cancellationChoice === "custom" ? values.cancellationText : values.cancellationChoice;
        if (
          !destinations.length ||
          !pickup ||
          !dropoff ||
          !cancellation ||
          ["title", "itinerary", "included"].some((key) => !values[key])
        )
          throw new Error(
            "Complete the destination, meeting points, itinerary, inclusions and cancellation policy.",
          );
        if (
          own("requests").some(
            (request) => request.packageId === row.id && !request.isExample && request.status === "Paid",
          ) &&
          (values.startDate !== row.startDate ||
            values.endDate !== row.endDate ||
            Number(values.capacity) !== row.capacity ||
            Math.round(Number(values.price) * 100) !== row.priceCents)
        ) {
          throw new Error("Dates, price and capacity are locked while confirmed bookings exist.");
        }
        if (values.endDate < values.startDate)
          throw new Error("End date must be on or after the start date.");
        const tripNights = (Date.parse(values.endDate) - Date.parse(values.startDate)) / 86400000;
        if (tripNights > 0 && accommodation.mode !== "included")
          throw new Error("Include accommodation in an overnight package.");
        if (accommodation.mode === "included" && accommodation.nights !== tripNights)
          throw new Error("Include accommodation for each night of the package.");

        const interests = A.packageInterests({ interests: data.getAll("interests") });
        if (!interests.length) throw new Error("Choose at least one package interest.");
        const hostedCooking = window.RoamlyCooking.read(data);
        if (hostedCooking && !interests.includes("culinary"))
          throw new Error("Choose Culinary & Food to include a hosted cooking experience.");
        const { price, ...details } = values;
        delete details.interests;
        for (const name of Object.keys(details)) if (name.startsWith("cooking-")) delete details[name];
        for (const key of [
          "destinationChoice",
          "cancellationChoice",
          "cancellationText",
          "stayMode",
          "stayName",
          "stayNights",
          "stayRoom",
          "stayMeals",
        ])
          delete details[key];
        const additions = media.filter((item) => item.file);
        const addedIds = additions.map(({ id }) => id);
        const attachments = media.map(({ id, name }) => ({ id, name }));
        if (addedIds.length) await window.RoamlyOfferMedia.save(additions);
        try {
          if (!stillCurrent()) {
            if (addedIds.length) await window.RoamlyOfferMedia.remove(addedIds);
            return;
          }
          A.save("packages", {
            ...details,
            accommodation,
            id: row.id || crypto.randomUUID(),
            agencyId: account.id,
            isExample: row.isExample || false,
            media: attachments,
            destination: destinations.join(" · "),
            destinations,
            pickup,
            dropoff,
            cancellation,
            hostedCooking,
            interests,
            priceCents: Math.round(Number(price) * 100),
            capacity: Number(values.capacity),
            published: row.published || false,
          });
        } catch (error) {
          if (addedIds.length) window.RoamlyOfferMedia.remove(addedIds).catch(() => {});
          throw error;
        }
        const removed = (row.media || [])
          .filter((item) => !attachments.some(({ id }) => id === item.id))
          .map(({ id }) => id);
        if (removed.length) window.RoamlyOfferMedia.remove(removed).catch(() => {});
      },
      row.published ? "Save changes" : "Save draft",
      true,
    );
    startPackageWizard();

    connectStay();
    get("agency-add-stop").addEventListener("click", () => {
      get("agency-destinations").insertAdjacentHTML(
        "beforeend",
        locationSelect("Additional stop", "destinationChoice", "", true),
      );
      get("agency-destinations").lastElementChild.querySelector("select").focus();
    });
    function toggleField(name, visible) {
      const field = form.elements[name];
      field.closest("label").hidden = !visible;
      field.disabled = !visible;
      field.required = visible;
    }
    function syncOptions() {
      toggleField("pickupNote", form.elements.pickupChoice.value === "custom");
      toggleField("dropoffNote", form.elements.dropoffChoice.value === "custom");
      toggleField("cancellationText", form.elements.cancellationChoice.value === "custom");
      form.elements.endDate.min = form.elements.startDate.value;
    }
    for (const name of ["pickupChoice", "dropoffChoice", "cancellationChoice", "startDate"])
      form.elements[name].addEventListener("change", syncOptions);
    syncOptions();
    const preview = get("agency-media-preview");
    const files = get("agency-media-files");
    const uploader = get("agency-package-media");
    function showMedia() {
      clearPackageMedia();
      preview.replaceChildren();
      clearPackageMedia = window.RoamlyOfferMedia.attach(preview, media);
      files.innerHTML = media
        .map(
          ({ id, name }) =>
            "<li><span>" +
            h(name) +
            '</span><button class="secondary" type="button" data-remove-media="' +
            h(id) +
            '" aria-label="Remove ' +
            h(name) +
            '">Remove</button></li>',
        )
        .join("");
    }
    uploader.addEventListener("change", () => {
      const additions = [...uploader.files];
      uploader.value = "";
      if (get("editor-save").disabled) return;
      if (
        media.length + additions.length > 6 ||
        additions.some((file) => {
          const video = ["video/mp4", "video/webm"].includes(file.type);
          const image = ["image/jpeg", "image/png", "image/webp"].includes(file.type);
          return (!image && !video) || file.size > (video ? 30 : 5) * 1024 * 1024;
        })
      ) {
        get("editor-feedback").textContent =
          "Choose up to 6 JPG, PNG, WebP, MP4 or WebM files within the size limits.";
        return;
      }
      get("editor-feedback").textContent = "";
      media.push(...additions.map((file) => ({ id: crypto.randomUUID(), name: file.name, file })));
      showMedia();
    });
    files.addEventListener("click", (event) => {
      const button = event.target.closest("[data-remove-media]");
      if (!button || get("editor-save").disabled) return;
      media = media.filter(({ id }) => id !== button.dataset.removeMedia);
      showMedia();
    });
    showMedia();
  }
  const chat = { selected: "", query: "" };
  const readThreadKey = "roamly-agency-thread-read:" + account.id;
  const hiddenThreadKey = "roamly-agency-hidden-chats:" + account.id;
  const deleteChat = get("delete-traveler-chat");
  const inbox = () => {
    const hidden = new Set(P.read(hiddenThreadKey, []));
    return A.conversations()
      .filter((row) => row.agencyId === account.id && !hidden.has(row.id))
      .map((row) => ({
        ...row,
        travelerName: row.traveler,
        serviceTitle: row.title,
      }));
  };
  const threadMessages = (row) => row.messages;
  const outgoingMessage = (message) => message.by === "Agency";
  function incomingVersion(row) {
    const incoming = row.messages.filter((message) => !outgoingMessage(message));
    return incoming.length ? incoming.length + ":" + (incoming.at(-1).at || row.createdAt) : "";
  }
  function markThreadRead(row) {
    const version = incomingVersion(row),
      read = P.read(readThreadKey, {});
    if (version && read[row.id] !== version) P.write(readThreadKey, { ...read, [row.id]: version });
  }
  const renderMessages = window.RoamlyPartnerViews.chatView({
    view,
    platform: P,
    chat,
    readThreadKey,
    visibleChatRequests: inbox,
    threadMessages,
    outgoingMessage,
    incomingVersion,
    markThreadRead,
    replyLimit: 500,
    conversationActions: (row) =>
      A.catalog().some(({ id }) => id === row.packageId)
        ? action(row.custom ? "Revise custom offer" : "Send custom offer", "custom-offer", row.id, true)
        : "",
  });
  const seenCommunityKey = "roamly-agency-community-seen:" + account.id;
  const communityMentions = () =>
    P.read("roamly-community-posts", [])
      .filter((post) => post.supplierMention?.id === account.id || post.supplierReview?.id === account.id)
      .sort((a, b) => (Date.parse(b.createdAt) || 0) - (Date.parse(a.createdAt) || 0));
  const renderCommunity = window.RoamlyPartnerViews.communityView({
    view,
    platform: P,
    account,
    seenCommunityKey,
    communityMentions,
    origin: "agency-mentions",
  });
  view.addEventListener("submit", (event) => {
    if (!event.target.matches("[data-reply]")) return;
    event.preventDefault();
    if (office()?.id !== account.id) return location.reload();
    const text = new FormData(event.target).get("reply");
    try {
      A.reply(chat.selected, text);
      event.target.reset();
      renderMessages();
      get("traveler-chat-reply")?.focus();
      get("feedback").textContent = "Message sent.";
    } catch (error) {
      get("feedback").textContent = error.message;
    }
  });
  view.addEventListener("click", (event) => {
    const link = event.target.closest("[data-community-post]");
    if (link) {
      const seen = new Set(P.read(seenCommunityKey, []));
      seen.add(link.dataset.communityPost);
      P.write(seenCommunityKey, [...seen]);
    }
    const button = event.target.closest("[data-thread], [data-chat-back], [data-delete-chat]");
    if (!button || office()?.id !== account.id) return;
    if (button.dataset.deleteChat) {
      const row = inbox().find(({ id }) => id === button.dataset.deleteChat);
      if (!row) return;
      deleteChat.dataset.threadId = row.id;
      get("delete-traveler-chat-title").textContent =
        "Delete chat with " + (row.traveler || "this traveler") + "?";
      deleteChat.showModal();
      return;
    }
    chat.selected = button.dataset.thread || "";
    renderMessages();
    get(chat.selected ? "traveler-chat-reply" : "traveler-chat-search")?.focus();
  });
  deleteChat.addEventListener("submit", (event) => {
    event.preventDefault();
    if (event.submitter?.value === "delete" && office()?.id === account.id) {
      const id = deleteChat.dataset.threadId;
      const hidden = new Set(P.read(hiddenThreadKey, []));
      hidden.add(id);
      P.write(hiddenThreadKey, [...hidden]);
      renderMessages();
      get("feedback").textContent = "Chat deleted from your inbox.";
    }
    deleteChat.close();
  });
  function billing() {
    const access = P.entitlement();
    const active = enabled();
    const end = ["agency-monthly", "agency-annual"].includes(access.plan)
      ? Date.parse(access.expiresAt)
      : NaN;
    const date = Number.isFinite(end)
      ? new Intl.DateTimeFormat("en-JO", { dateStyle: "medium", timeZone: "Asia/Amman" }).format(end)
      : "";
    view.innerHTML =
      '<section class="card subscription-overview"><dl><div><dt>One-time registration</dt><dd>' +
      (P.partnerRegistered("agency") ? "Paid" : "Not paid") +
      "</dd></div><div><dt>Subscription</dt><dd>" +
      (date ? (access.plan === "agency-monthly" ? "Monthly" : "Annual") : "No subscription") +
      "</dd></div><div><dt>Time remaining</dt><dd>" +
      (active
        ? Math.ceil((end - Date.now()) / 86400000) + " days left <small>Ends " + h(date) + "</small>"
        : date && end <= Date.now()
          ? "Expired <small>" + h(date) + "</small>"
          : "—") +
      '</dd></div></dl><div class="actions subscription-actions"><small>Registration: USD 33 once · Monthly: USD 55 · Annual: USD 550 · Booking commission: 20%</small><a class="button" href="../travelerDashboard/pricing.html#agency-plans">View agency plans</a></div></section>';
  }
  const departureFormat = new Intl.DateTimeFormat("en-JO", {
    day: "numeric",
    month: "short",
    year: "numeric",
    timeZone: "UTC",
  });
  function renderPackages() {
    const rows = [...own("packages")].sort(
      (a, b) => String(a.startDate).localeCompare(String(b.startDate)) || a.title.localeCompare(b.title),
    );
    directory(
      "Jordan packages",
      enabled()
        ? "Manage your departures and published packages."
        : "Prepare drafts. Publishing requires an active office subscription.",
      action('<i class="fa-solid fa-plus" aria-hidden="true"></i> Add package', "package", "", true),
      ["Package", "Departure", "Price / person", "Status", "Actions"],
      rows.map((row, index) => {
        const menuId = "package-actions-" + index;
        const date = Date.parse(row.startDate);
        const costs =
          ["hotelCost", "transportCost", "activityCost"].reduce(
            (sum, field) => sum + Math.round(Number(row[field] || 0) * 100),
            0,
          ) +
          A.read("coordination")
            .filter(
              (request) =>
                request.agencyId === account.id && request.packageId === row.id && request.attached,
            )
            .reduce((sum, request) => sum + (request.quote || 0), 0);
        const gross = row.priceCents * row.capacity;
        const price = new Intl.NumberFormat("en-JO", {
          minimumFractionDigits: 2,
          maximumFractionDigits: 3,
        }).format(row.priceCents / 100);
        return [
          '<span class="agency-package-name">' +
            h(row.title) +
            '</span><small class="agency-package-categories">' +
            A.packageInterests(row)
              .map((id) => h(A.interests[id]))
              .join(" · ") +
            "</small>",
          '<span class="agency-date">' +
            h(Number.isFinite(date) ? departureFormat.format(date) : row.startDate) +
            '</span><small class="agency-package-origin">' +
            h(audiences[row.audience]) +
            "</small>",
          '<span class="agency-price">JOD ' +
            h(price) +
            "</span>" +
            (costs
              ? '<small class="agency-package-origin">Est. at capacity · ' +
                A.money(gross - Math.round(gross * 0.2) - costs) +
                "</small>"
              : ""),
          '<span class="agency-publish-state' +
            (row.published ? " is-published" : "") +
            '">' +
            (row.published ? "Published" : "Draft") +
            "</span>",
          action("Edit", "package", row.id) +
            '<button class="secondary agency-more" type="button" popovertarget="' +
            menuId +
            '" aria-label="More actions for ' +
            h(row.title) +
            '"><i class="fa-solid fa-ellipsis" aria-hidden="true"></i></button>' +
            '<div class="agency-package-menu" id="' +
            menuId +
            '" popover>' +
            action(row.published ? "Unpublish" : "Publish", "publish", row.id) +
            action("Remove package", "remove-package", row.id) +
            "</div>",
        ];
      }),
      "agency-package-table",
    );
    for (const trigger of view.querySelectorAll("[popovertarget]")) {
      trigger.addEventListener("click", () => {
        const menu = get(trigger.getAttribute("popovertarget"));
        const rect = trigger.getBoundingClientRect();
        const bottomSpace = window.innerHeight - rect.bottom;
        menu.style.right = Math.max(8, window.innerWidth - rect.right) + "px";
        menu.style.top = bottomSpace >= 116 ? rect.bottom + 5 + "px" : "auto";
        menu.style.bottom = bottomSpace >= 116 ? "auto" : window.innerHeight - rect.top + 5 + "px";
      });
    }
  }
  function render() {
    if (office()?.id !== account.id) return location.replace("../travelerDashboard/sign-in.html");
    const status = office().agencyStatus;
    const requested = location.hash.slice(1) || "dashboard";
    const current = office().mustChangePassword ? "profile" : requested;
    const label =
      sections.find(([id]) => current === id)?.[1] ||
      { profile: "Office profile", billing: "Roamly subscription" }[current] ||
      "Dashboard";
    get("heading").textContent = label;
    get("account-name").textContent = office().businessName;
    get("access-status").textContent = enabled()
      ? "Active"
      : status === "approved"
        ? "Subscription required"
        : status === "pending"
          ? "Pending approval"
          : status === "needs-information"
            ? "Information required"
            : "Application declined";
    get("access-status").dataset.status = enabled() ? "active" : "pending";
    const seen = new Set(P.read(seenCommunityKey, []));
    const unread = communityMentions().filter(({ id }) => !seen.has(id)).length;
    get("navigation").innerHTML = (office().mustChangePassword ? [] : sections)
      .map(
        ([id, name, icon]) =>
          '<a class="admin-nav-link' +
          (current === id ? " active" : "") +
          '" href="#' +
          id +
          '"' +
          (current === id ? ' aria-current="page"' : "") +
          '><i class="fa-solid fa-' +
          icon +
          '" aria-hidden="true"></i><span>' +
          name +
          "</span>" +
          (id === "community" && unread
            ? '<span class="supplier-unread" aria-label="Unread mentions">' + unread + "</span>"
            : "") +
          "</a>",
      )
      .join("");
    if (current === "billing") return billing();
    if (current === "profile") {
      const profile = office();
      view.innerHTML =
        '<section class="card agency-profile">' +
        (status === "needs-information"
          ? '<p class="agency-note">' + h(profile.agencyReviewNote) + "</p>"
          : "") +
        '<div class="bar"><h2>' +
        h(profile.businessName) +
        "</h2>" +
        action("Edit profile", "profile") +
        "</div><p>" +
        h(profile.email) +
        "</p><p>" +
        h(profile.officePhone || "") +
        "</p><p>" +
        h(profile.officeLocation || "") +
        "</p>" +
        (profile.agencyLicense ? "<p>Tourism license · " + h(profile.agencyLicense) + "</p>" : "") +
        "</section>";
      return;
    }
    if (current === "packages") return renderPackages();
    if (current === "requests") return renderMessages();
    if (current === "community") return renderCommunity();
    if (current === "bookings") {
      return directory(
        "Bookings",
        "Confirmed bookings, Roamly commission and the amount due to your office.",
        "",
        ["Traveler", "Package", "Group", "Total", "Status", "Roamly fee", "Office share"],
        own("requests")
          .filter((row) => row.status === "Paid")
          .sort((a, b) => b.createdAt.localeCompare(a.createdAt))
          .map((row) => [
            h(row.traveler),
            h(row.title) +
              (row.customId ? " · Custom offer" : "") +
              (row.details
                ? '<small class="agency-booking-stay">' +
                  h(A.accommodationText(row.details.accommodation)) +
                  "</small>"
                : ""),
            row.party,
            A.money(row.totalCents),
            tag("Confirmed · Paid"),
            A.money(row.commissionCents),
            A.money(row.netCents),
          ]),
      );
    }
    view.innerHTML =
      '<section class="dashboard-hero"><div class="dashboard-hero__content"><span class="hero-eyebrow">ROAMLY AGENCY STUDIO</span><h1>' +
      h(office().businessName) +
      '</h1><p>Build complete journeys in Jordan. Coordinate activities, publish packages and manage confirmed bookings.</p><div class="hero-actions"><a class="btn-hero-primary" href="#packages">Manage packages</a></div></div></section>' +
      (status === "needs-information"
        ? '<p class="agency-note"><a href="#profile">Update your office details</a> · ' +
          h(office().agencyReviewNote) +
          "</p>"
        : "") +
      '<details class="roamly-ai-preview"><summary>AI package assistant</summary><p>Prepare a day-by-day package draft or a coordination request from the details you choose.</p><small>AI connection pending</small></details>' +
      '<div class="grid">' +
      [
        ["packages", "Packages", own("packages").length],
        ["requests", "Traveler messages", inbox().length],
        ["bookings", "Paid bookings", own("requests").filter((r) => r.status === "Paid").length],
      ]
        .map(
          ([id, title, count]) =>
            '<a class="card category" href="#' +
            id +
            '"><h3>' +
            title +
            '</h3><strong class="metric">' +
            count +
            "</strong></a>",
        )
        .join("") +
      '</div><a class="button secondary" href="' +
      packageUrl +
      '">Browse the traveler catalog</a>';
  }
  view.addEventListener("click", (event) => {
    const button = event.target.closest("[data-action]");
    if (!button || office()?.id !== account.id) return;
    const { action: command, id } = button.dataset;
    button.closest(".agency-package-menu")?.hidePopover();
    const offer = own("packages").find((row) => row.id === id);
    if (command === "package") return packageEditor(offer);
    if (command === "custom-offer") {
      const row = inbox().find((thread) => thread.id === id);
      if (row) customOfferEditor(row);
      return;
    }
    if (command === "profile") {
      const profile = office();
      return openEditor(
        "Edit office profile",
        input("Office name", "businessName", profile.businessName, 'required maxlength="100"') +
          columns(
            input("Phone (optional)", "officePhone", profile.officePhone, 'type="tel" maxlength="32"'),
            input(
              "Office location (optional)",
              "officeLocation",
              profile.officeLocation,
              'maxlength="120"',
            ),
          ) +
          (profile.agencyStatus === "needs-information"
            ? input(
                "Tourism license number",
                "agencyLicense",
                profile.agencyLicense,
                'required maxlength="80"',
              ) + textarea("Reply to Roamly", "agencyApplicationReply", "")
            : ""),
        (data) => {
          const values = fields(data);
          if (!values.businessName) throw new Error("Enter the office name.");
          if (office().agencyStatus === "needs-information") {
            if (!values.agencyLicense || !values.agencyApplicationReply)
              throw new Error("Enter the license number and reply.");
            values.agencyStatus = "pending";
          }
          P.write(
            "roamlyLocalAccounts",
            P.read("roamlyLocalAccounts", []).map((row) =>
              row.id === account.id ? { ...row, ...values } : row,
            ),
          );
        },
      );
    }
    if (command === "publish" && offer) {
      if (!offer.published && (!enabled() || offer.startDate < A.today())) {
        get("feedback").textContent =
          "Publishing requires an active subscription and a current departure date.";
        return;
      }
      if (!offer.published && !offer.accommodation && offer.startDate !== offer.endDate) {
        get("feedback").textContent =
          "Add the included accommodation before publishing this overnight package.";
        return;
      }
      A.save("packages", { ...offer, published: !offer.published });
      render();
    }
    if (command === "remove-package" && offer) {
      openEditor(
        "Remove package?",
        "<p>" + h(offer.title) + " will be removed from your catalog.</p>",
        () => {
          if (
            own("requests").some((row) => row.packageId === id && !row.isExample && row.status === "Paid")
          )
            throw new Error("This package has a confirmed booking. Unpublish the package instead.");
          A.write(
            "packages",
            A.read("packages").filter((row) => row.id !== id),
          );
          if (offer.media?.length)
            window.RoamlyOfferMedia.remove(offer.media.map(({ id }) => id)).catch(() => {});
        },
        "Remove",
      );
    }
  });
  form.addEventListener("submit", async (event) => {
    event.preventDefault();
    if (office()?.id !== account.id) {
      location.reload();
      return;
    }
    if (packageWizard) {
      if (packageWizard.index < packageSteps.length - 1) {
        movePackageStep(packageWizard.index + 1);
        return;
      }
      for (let index = 0; index < packageSteps.length; index++) if (!validatePackageStep(index)) return;
    }
    const save = saveEditor;
    const stillCurrent = () => dialog.open && saveEditor === save && office()?.id === account.id;
    const button = get("editor-save");
    button.disabled = true;
    try {
      await save(new FormData(form), stillCurrent);
      if (!stillCurrent()) return;
      dialog.close();
      render();
      get("feedback").textContent = "Changes saved.";
    } catch (error) {
      if (stillCurrent()) get("editor-feedback").textContent = error.message;
    } finally {
      if (saveEditor === save) button.disabled = false;
    }
  });
  dialog
    .querySelectorAll("[data-close]")
    .forEach((button) => button.addEventListener("click", () => dialog.close()));
  const toggle = get("profile-toggle"),
    menu = get("agency-menu");
  function showMenu(open) {
    menu.hidden = !open;
    toggle.setAttribute("aria-expanded", String(open));
  }
  toggle.addEventListener("click", () => showMenu(menu.hidden));
  menu.addEventListener("click", () => {
    showMenu(false);
    toggle.focus();
  });
  document.addEventListener("click", (event) => {
    if (!event.target.closest(".profile-menu-wrap")) showMenu(false);
  });
  document.addEventListener("keydown", (event) => {
    if (event.key === "Escape" && !menu.hidden) {
      showMenu(false);
      toggle.focus();
    }
  });
  get("agency-logout").addEventListener("click", () => {
    for (const storage of [localStorage, sessionStorage]) storage.removeItem("roamlySignedInEmail");
  });
  window.addEventListener("hashchange", () => {
    get("feedback").textContent = "";
    render();
  });
  window.addEventListener("storage", () => {
    if (!dialog.open && !deleteChat.open) render();
  });
  window.addEventListener("pageshow", (event) => {
    if (event.persisted) render();
  });
  render();
})();
