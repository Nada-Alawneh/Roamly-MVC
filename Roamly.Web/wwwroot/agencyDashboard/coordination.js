(function () {
  "use strict";
  const P = window.RoamlyPlatform,
    A = window.RoamlyAgency;
  const user = P.account();
  if (!["agency", "supplier"].includes(user?.role)) {
    location.replace("../travelerDashboard/sign-in.html");
    return;
  }
  const office = user.role === "agency";
  const get = (id) => document.getElementById(id);
  const h = A.escape;
  const read = () => A.read("coordination");
  const packages = () => A.mine("packages", user);
  const companies = () => P.read("roamlyLocalAccounts", []);
  const approved = (account) =>
    account &&
    !account.suspended &&
    account[account.role === "agency" ? "agencyStatus" : "supplierStatus"] === "approved";
  const validOffice = () => approved(P.account());
  const eligibleSuppliers = () =>
    companies().filter((account) => account.role === "supplier" && approved(account));
  const owns = (row) => row[office ? "agencyId" : "supplierId"] === user.id;
  const status = (row) =>
    row.status === "Quoted" && row.quoteUntil < A.today() ? "Quote expired" : row.status;
  const option = (value, label) => '<option value="' + h(value) + '">' + h(label) + "</option>";
  const places = new Set(
    window.RoamlyJordanLocations.flatMap(([, , locations]) => locations.map(([name]) => name)),
  );
  const text = (data, key) => String(data.get(key) || "").trim();
  const actions = (row, markup) =>
    '<form class="agency-request-form" data-coordinate="' + h(row.id) + '">' + markup + "</form>";
  get("coordination-back").href = office ? "index.html" : "../supplierDashboard/index.html";
  get("coordination-intro").textContent = office
    ? "Ask a supplier about an activity for a package. Group costs stay between the two partners."
    : "Review activity requests from travel offices, clarify the details and send a private group quote.";
  function quoteForm(row) {
    return (
      actions(
        row,
        '<label>Group quote (JOD)<input name="amount" type="number" min=".01" step=".01" required></label>' +
          '<label>Quote valid through<input name="until" type="date" min="' +
          A.today() +
          '" max="' +
          h(row.date) +
          '" required></label>' +
          '<label>What’s included, payment and cancellation terms<textarea name="terms" maxlength="800" required></textarea></label>' +
          '<button type="submit" name="action" value="Quoted">Send quote</button>',
      ) +
      actions(
        row,
        '<label>Clarification or reason<textarea name="note" maxlength="400" required></textarea></label>' +
          '<div class="coordination-actions"><button name="action" value="Needs details">Ask for details</button><button class="secondary" name="action" value="Declined">Decline</button></div>',
      )
    );
  }
  function render() {
    const drafts = office ? packages().filter((row) => !row.published && row.startDate >= A.today()) : [];
    const suppliers = eligibleSuppliers();
    get("coordination-new").innerHTML =
      office && validOffice()
        ? '<section class="agency-package"><h2>New activity request</h2>' +
          (drafts.length && suppliers.length
            ? '<form class="agency-request-form" id="coordinate-create"><label>Draft package<select name="packageId" required>' +
              option("", "Choose a package") +
              drafts.map((row) => option(row.id, row.title)).join("") +
              '</select></label><label>Supplier<select name="supplierId" required>' +
              option("", "Choose a supplier") +
              suppliers.map((row) => option(row.id, row.businessName || row.name)).join("") +
              '</select></label><label>Activity<input name="activity" maxlength="120" required></label>' +
              '<label>Date and time<input name="date" type="date" min="' +
              A.today() +
              '" required><input name="time" type="time" required></label>' +
              '<label>Activity location in Jordan<select name="location" required>' +
              option("", "Choose a location") +
              [...places]
                .sort((a, b) => a.localeCompare(b))
                .map((place) => option(place, place))
                .join("") +
              '</select></label><label>Expected group budget (JOD)<input name="budget" type="number" min=".01" step=".01"></label><label>Group size<input name="party" type="number" min="1" max="500" required></label>' +
              '<label>What should the activity include?<textarea name="requirements" maxlength="600" required></textarea></label>' +
              '<button type="submit">Send activity request</button></form>'
            : "<p>Add a future draft and make sure an approved supplier is available.</p>") +
          "</section>"
        : "";
    const partners = new Map(companies().map((row) => [row.id, row]));
    const rows = read()
      .filter(owns)
      .sort((a, b) => b.updatedAt.localeCompare(a.updatedAt));
    get("coordination-list").innerHTML =
      "<h2>Activity requests</h2>" +
      (rows.length
        ? rows
            .map((row) => {
              const state = status(row);
              const partner = partners.get(office ? row.supplierId : row.agencyId);
              let controls = "";
              if (validOffice()) {
                if (!office && state === "Awaiting reply") controls = quoteForm(row);
                if (office && state === "Needs details")
                  controls = actions(
                    row,
                    '<label>Reply<textarea name="note" maxlength="400" required></textarea></label><button name="action" value="Awaiting reply">Send details</button>',
                  );
                if (office && state === "Quoted")
                  controls = actions(
                    row,
                    '<div class="coordination-actions"><button name="action" value="Confirmed">Confirm agreement</button><button class="secondary" name="action" value="Cancelled">Close request</button></div>',
                  );
                if (
                  office &&
                  state === "Confirmed" &&
                  !row.attached &&
                  packages().some((pkg) => pkg.id === row.packageId && !pkg.published)
                ) {
                  controls = actions(
                    row,
                    '<button name="action" value="attach">Add activity to package itinerary</button>',
                  );
                }
              }
              const closed = ["Declined", "Cancelled", "Quote expired"].includes(state);
              if (validOffice() && !closed)
                controls += actions(
                  row,
                  '<label>Message partner<textarea name="note" maxlength="400" required></textarea></label><button name="action" value="message">Send message</button>',
                );
              return (
                '<details class="agency-package"><summary>' +
                h(row.activity) +
                ' · <span class="agency-tag">' +
                h(state) +
                "</span></summary><p>" +
                h(partner?.businessName || partner?.name || "Partner") +
                " · " +
                h(row.packageTitle) +
                " · " +
                h(row.date) +
                " · " +
                h(row.time) +
                " · " +
                row.party +
                " travelers" +
                (row.location ? " · " + h(row.location) : "") +
                (row.budget ? " · Budget " + A.money(row.budget) : "") +
                "</p><p>" +
                h(row.requirements) +
                "</p>" +
                row.notes.map((line) => "<p>" + h(line) + "</p>").join("") +
                (row.quote
                  ? "<p><strong>" +
                    A.money(row.quote) +
                    " for the group</strong> · Valid through " +
                    h(row.quoteUntil) +
                    "</p><p>" +
                    h(row.terms) +
                    "</p>"
                  : "") +
                (row.attached ? "<p>Added to package itinerary.</p>" : "") +
                controls +
                "</details>"
              );
            })
            .join("")
        : "<p>No coordination requests yet.</p>");
  }
  function create(data) {
    const pkg = packages().find((row) => row.id === data.get("packageId") && !row.published);
    const supplier = eligibleSuppliers().find((row) => row.id === data.get("supplierId"));
    const date = text(data, "date"),
      time = text(data, "time"),
      activity = text(data, "activity"),
      requirements = text(data, "requirements");
    const party = Number(data.get("party"));
    const location = text(data, "location");
    const budget = Math.round(Number(data.get("budget")) * 100);
    if (
      !office ||
      !pkg ||
      !supplier ||
      !activity ||
      !places.has(location) ||
      !requirements ||
      !time ||
      !date ||
      date < A.today() ||
      date < pkg.startDate ||
      date > pkg.endDate ||
      !Number.isInteger(party) ||
      party < 1 ||
      party > pkg.capacity
    )
      throw new Error("Check the package, date and group size.");
    A.save("coordination", {
      id: crypto.randomUUID(),
      agencyId: user.id,
      supplierId: supplier.id,
      packageId: pkg.id,
      packageTitle: pkg.title,
      activity,
      date,
      time,
      party,
      location,
      budget,
      requirements,
      status: "Awaiting reply",
      notes: [],
      updatedAt: new Date().toISOString(),
    });
  }
  function update(form, data, decision) {
    const row = read().find((item) => item.id === form.dataset.coordinate && owns(item));
    if (!row) throw new Error("This request is unavailable.");
    const state = status(row);
    const next = { ...row, updatedAt: new Date().toISOString() };
    const note = text(data, "note");
    if (decision === "message" && !["Declined", "Cancelled", "Quote expired"].includes(state)) {
      if (!note || note.length > 400) throw new Error("Enter a message up to 400 characters.");
      next.notes = [...row.notes, (office ? "Office: " : "Supplier: ") + note];
      A.save("coordination", next);
      return;
    }
    if (!office && state === "Awaiting reply" && decision === "Quoted") {
      next.quote = Math.round(Number(data.get("amount")) * 100);
      next.quoteUntil = text(data, "until");
      next.terms = text(data, "terms");
      if (
        !Number.isSafeInteger(next.quote) ||
        next.quote < 1 ||
        !next.terms ||
        next.quoteUntil < A.today() ||
        next.quoteUntil > row.date
      )
        throw new Error("Check the quote, deadline and terms.");
    } else if (
      (!office && state === "Awaiting reply" && ["Needs details", "Declined"].includes(decision)) ||
      (office && state === "Needs details" && decision === "Awaiting reply")
    ) {
      if (!note) throw new Error("Write an explanation.");
      next.notes = [...row.notes, (office ? "Office: " : "Supplier: ") + note];
    } else if (office && state === "Quoted" && ["Confirmed", "Cancelled"].includes(decision)) {
      if (
        decision === "Confirmed" &&
        !approved(eligibleSuppliers().find((account) => account.id === row.supplierId))
      )
        throw new Error("This supplier is unavailable.");
    } else if (office && state === "Confirmed" && decision === "attach" && !row.attached) {
      const pkg = packages().find((item) => item.id === row.packageId && !item.published);
      if (!pkg || row.date < pkg.startDate || row.date > pkg.endDate)
        throw new Error("The package draft or activity dates have changed.");
      const activityLine =
        row.date +
        " · " +
        row.time +
        " — " +
        row.activity +
        (row.location ? " · " + row.location : "") +
        ". " +
        row.requirements;
      A.save("packages", {
        ...pkg,
        itinerary: pkg.itinerary + "\n" + activityLine,
        included: pkg.included + "\n" + row.activity + ".",
      });
      next.attached = true;
      A.save("coordination", next);
      return;
    } else throw new Error("This action is unavailable.");
    next.status = decision;
    A.save("coordination", next);
  }
  document.addEventListener("submit", (event) => {
    const form = event.target;
    if (form.id !== "coordinate-create" && !form.dataset.coordinate) return;
    event.preventDefault();
    try {
      if (P.account()?.id !== user.id || !validOffice())
        throw new Error("This account cannot update requests.");
      const data = new FormData(form);
      if (form.id === "coordinate-create") create(data);
      else update(form, data, event.submitter?.value);
      render();
      if (form.dataset.coordinate) {
        [...document.querySelectorAll("[data-coordinate]")]
          .find((candidate) => candidate.dataset.coordinate === form.dataset.coordinate)
          ?.closest("details")
          .setAttribute("open", "");
      }
      get("coordination-feedback").textContent = "Saved.";
    } catch (error) {
      get("coordination-feedback").textContent = error.message;
    }
  });
  window.addEventListener("storage", render);
  render();
})();
