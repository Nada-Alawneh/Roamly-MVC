(() => {
  "use strict";
  const platform = window.RoamlyPlatform;
  const account = platform.account();
  if (account?.role !== "supplier") {
    location.replace("../travelerDashboard/sign-in.html");
    return;
  }

  const {
    categories,
    employeeForm,
    renderLanguagePicker,
    showEmployeePane,
    isQualificationImage,
    readQualificationImage,
  } = window.RoamlyTeamEditor;
  const staffKey = "roamly-supplier-staff:" + account.id;
  const serviceKey = "roamly-market-services";
  const requestKey = "roamly-market-requests";
  const companyName = account.businessName || account.name;
  const readStaff = () =>
    platform.read(
      staffKey,
      platform
        .read("roamly-supplier-employees", [])
        .filter((employee) => employee.supplierId === account.id),
    );
  const allServices = () => platform.read(serviceKey, []);
  const readServices = () =>
    allServices().filter((item) => item.supplierId === account.id && item.category !== "restaurants");

  const get = (id) => document.getElementById(id);
  const view = get("view");
  const dialog = get("editor");
  const form = get("editor-form");
  const html = (value = "") =>
    String(value).replace(
      /[&<>"']/g,
      (char) => ({ "&": "&amp;", "<": "&lt;", ">": "&gt;", '"': "&quot;", "'": "&#39;" })[char],
    );
  const usd = new Intl.NumberFormat("en", { style: "currency", currency: "USD" });

  function access() {
    const current = platform.account();
    if (current?.id !== account.id) return "Signed out";
    if (current.supplierStatus === "pending") return "Pending approval";
    if (current.supplierStatus !== "approved") return "Application declined";
    return platform.hasActiveSupplierSubscription(current) ? "Active" : "Subscription required";
  }

  function renderBilling(status) {
    const registered = platform.supplierRegistered();
    const subscription = platform.entitlement();
    const plan =
      subscription.plan === "supplier"
        ? "Monthly"
        : subscription.plan === "supplier-annual"
          ? "Annual"
          : "";
    const expiry = plan ? Date.parse(subscription.expiresAt) : NaN;
    const remaining = expiry - Date.now();
    const active = status === "Active" && remaining > 0;
    const expired = remaining <= 0;
    const date = Number.isFinite(expiry)
      ? new Intl.DateTimeFormat(undefined, { dateStyle: "medium", timeZone: "Asia/Amman" }).format(expiry)
      : "";
    const days = active ? Math.ceil(remaining / 86400000) : 0;
    view.innerHTML =
      '<section class="card subscription-overview" aria-label="Supplier subscription summary">' +
      '<dl><div><dt>One-time registration</dt><dd><span class="subscription-paid' +
      (registered ? " is-paid" : "") +
      '">' +
      (registered ? "Paid" : "Not paid") +
      "</span></dd></div>" +
      "<div><dt>Subscription</dt><dd>" +
      html(plan ? plan + (expired ? " · Expired" : "") : "No active subscription") +
      "</dd></div><div><dt>Time remaining</dt><dd>" +
      (active
        ? days + (days === 1 ? " day left" : " days left") + "<small>Ends " + html(date) + "</small>"
        : expired
          ? "Expired <small>" + html(date) + "</small>"
          : "—") +
      "</dd></div></dl>" +
      '<div class="actions subscription-actions"><small>Registration: USD 33 once · Monthly: USD 55 · Annual: USD 550 · Booking commission: 20%</small><a class="button" href="../travelerDashboard/pricing.html#supplier-plans">View supplier plans</a></div></section>';
  }

  const seenCommunityKey = "roamly-supplier-community-seen:" + account.id;
  function communityMentions() {
    return platform
      .read("roamly-community-posts", [])
      .filter((post) => post.supplierMention?.id === account.id || post.supplierReview?.id === account.id)
      .sort((a, b) => (Date.parse(b.createdAt) || 0) - (Date.parse(a.createdAt) || 0));
  }

  const renderCommunity = window.RoamlyPartnerViews.communityView({
    view,
    platform,
    account,
    seenCommunityKey,
    communityMentions,
  });
  view.addEventListener("click", (event) => {
    const link = event.target.closest("[data-community-post]");
    if (!link) return;
    const seen = new Set(platform.read(seenCommunityKey, []));
    seen.add(link.dataset.communityPost);
    platform.write(seenCommunityKey, [...seen]);
  });

  const readRequests = () => platform.read(requestKey, []);
  const ownsRequest = (item) => !item.tripOnly && item.supplierId === account.id;
  const readThreadKey = "roamly-traveler-threads-read:" + account.id;
  const hiddenThreadKey = "roamly-supplier-hidden-chats:" + account.id;
  const chat = { selected: "", query: "" };
  const chatDeleteDialog = get("delete-traveler-chat");
  const hiddenThreads = () => new Set(platform.read(hiddenThreadKey, []));
  function visibleChatRequests() {
    const hidden = hiddenThreads();
    return readRequests().filter(
      (request) => ownsRequest(request) && !hidden.has(request.id) && threadMessages(request).length,
    );
  }

  function threadMessages(request) {
    return [
      ...(request.message
        ? [{ from: request.travelerName, text: request.message, sender: "traveler", at: request.createdAt }]
        : []),
      ...(Array.isArray(request.messages) ? request.messages : []),
    ];
  }

  function outgoingMessage(message) {
    return (
      (message.sender || message.senderRole) === "supplier" ||
      (!(message.sender || message.senderRole) && [companyName, account.name].includes(message.from))
    );
  }

  function incomingVersion(request) {
    const incoming = threadMessages(request).filter(
      (message) => message.kind !== "notification" && !outgoingMessage(message),
    );
    return incoming.length ? incoming.length + ":" + (incoming.at(-1).at || request.createdAt || "") : "";
  }

  function markThreadRead(request) {
    const version = incomingVersion(request);
    if (!version) return;
    const read = platform.read(readThreadKey, {});
    if (read[request.id] !== version) platform.write(readThreadKey, { ...read, [request.id]: version });
  }

  const renderMessages = window.RoamlyPartnerViews.chatView({
    view,
    platform,
    chat,
    readThreadKey,
    visibleChatRequests,
    threadMessages,
    outgoingMessage,
    incomingVersion,
    markThreadRead,
  });

  const bookingPaid = (request) => ["Paid", "Paid (demo)"].includes(request.payment?.status);
  const isConfirmedBooking = (request) =>
    ownsRequest(request) && bookingPaid(request) && ["Confirmed", "Completed"].includes(request.status);
  const confirmedBookings = () => readRequests().filter(isConfirmedBooking);

  const bookingView = { query: "", category: "all", date: "", page: 0 };

  function bookingDateLabel(date) {
    if (!/^\d{4}-\d{2}-\d{2}$/.test(date || "")) return date || "—";
    const value = new Date(date + "T00:00:00Z");
    return Number.isFinite(value.getTime())
      ? new Intl.DateTimeFormat(undefined, { dateStyle: "medium", timeZone: "UTC" }).format(value)
      : date;
  }

  function renderBookingRows() {
    const bookings = confirmedBookings().sort((a, b) =>
      String(b.createdAt || "").localeCompare(String(a.createdAt || "")),
    );
    const query = bookingView.query.trim().toLocaleLowerCase();
    const matching = bookings.filter((booking) => {
      const category = serviceCategory(booking.category || booking.serviceSnapshot?.category);
      return (
        (bookingView.category === "all" || category?.id === bookingView.category) &&
        (!bookingView.date || booking.date === bookingView.date) &&
        [booking.travelerName, booking.serviceTitle].some((item) =>
          String(item || "")
            .toLocaleLowerCase()
            .includes(query),
        )
      );
    });
    const pages = Math.max(1, Math.ceil(matching.length / SERVICE_ROWS));
    bookingView.page = Math.min(Math.max(bookingView.page, 0), pages - 1);
    const rows = matching.slice(bookingView.page * SERVICE_ROWS, (bookingView.page + 1) * SERVICE_ROWS);
    const results = get("booking-results");
    results.innerHTML =
      '<div class="booking-results-heading"><h2>Confirmed bookings</h2><span>' +
      matching.length +
      (matching.length === 1 ? " booking" : " bookings") +
      "</span></div>" +
      (rows.length
        ? '<div class="booking-table-wrap"><table class="directory-table booking-table"><thead><tr><th scope="col">Service</th><th scope="col">Traveler</th>' +
          '<th scope="col">Trip date</th><th scope="col">People</th><th scope="col">Traveler paid</th><th scope="col">Your share</th></tr></thead><tbody>' +
          rows
            .map((booking) => {
              const amounts = platform.finances(booking);
              const format = (cents) =>
                html(
                  new Intl.NumberFormat(undefined, {
                    style: "currency",
                    currency: amounts.currency || "USD",
                  }).format(cents / 100),
                );
              const category = serviceCategory(booking.category || booking.serviceSnapshot?.category);
              const fields = [
                ["Traveler", html(booking.travelerName || "Traveler")],
                ["Trip date", html(bookingDateLabel(booking.date))],
                ["People", html(booking.travelers || "—")],
                [
                  "Traveler paid",
                  format(amounts.grossCents) +
                    (booking.payment.status === "Paid (demo)" && !booking.example
                      ? " <small>Simulated payment</small>"
                      : ""),
                ],
                ["Your share", format(amounts.netCents)],
              ];
              return (
                '<tr><th scope="row"><strong>' +
                html(booking.serviceTitle || "Service booking") +
                "</strong>" +
                (booking.example ? ' <small class="booking-example">Example</small>' : "") +
                (category ? '<span class="booking-category">' + html(category.name) + "</span>" : "") +
                "</th>" +
                fields
                  .map(
                    ([label, value]) =>
                      '<td><span class="booking-mobile-label" aria-hidden="true">' +
                      label +
                      "</span><span>" +
                      value +
                      "</span></td>",
                  )
                  .join("") +
                "</tr>"
              );
            })
            .join("") +
          "</tbody></table></div>" +
          offerPager(bookingView.page, pages, "booking-page")
        : '<p class="employee-empty">' +
          (bookings.length
            ? "No bookings match these filters."
            : "Bookings appear here after the traveler completes payment.") +
          "</p>");
  }

  function renderBookingRequests() {
    view.innerHTML =
      '<section class="card booking-toolbar"><div class="employee-filters booking-filters">' +
      '<label class="employee-search">Search bookings<span class="employee-search-field"><i class="fa-solid fa-magnifying-glass" aria-hidden="true"></i>' +
      '<input id="booking-search" type="search" placeholder="Traveler or service"></span></label>' +
      '<label>Category<select id="booking-category"><option value="all">All categories</option>' +
      categories.map(({ id, name }) => '<option value="' + id + '">' + html(name) + "</option>").join("") +
      '</select></label><label>Trip date<input id="booking-date" type="date"></label></div></section>' +
      '<section class="card booking-list" id="booking-results"></section>';
    for (const [id, key, event] of [
      ["booking-search", "query", "input"],
      ["booking-category", "category", "change"],
      ["booking-date", "date", "change"],
    ]) {
      const input = get(id);
      input.value = bookingView[key];
      input.addEventListener(event, () => {
        bookingView[key] = input.value;
        bookingView.page = 0;
        renderBookingRows();
      });
    }
    renderBookingRows();
  }

  view.addEventListener("submit", (event) => {
    const reply = event.target.closest("[data-reply]");
    if (!reply) return;
    event.preventDefault();
    if (platform.account()?.id !== account.id) return location.reload();
    const requests = readRequests();
    const request = requests.find((item) => item.id === chat.selected && ownsRequest(item));
    const body = String(new FormData(reply).get("reply") || "").trim();
    if (!request || !body || body.length > 2000) return;
    request.messages = [
      ...(request.messages || []),
      { from: companyName, sender: "supplier", text: body, at: new Date().toISOString() },
    ];
    platform.write(requestKey, requests);
    reply.reset();
    renderMessages();
    get("traveler-chat-reply")?.focus();
    get("feedback").textContent = "Message sent.";
  });

  const assignedIds = (service) =>
    service.employeeIds ||
    service.teamMemberIds ||
    (service.team || []).map((member) => member.employeeId).filter(Boolean);
  const employeeCount = (count) => count + (count === 1 ? " employee" : " employees");
  const employeeDirectory = { query: "", group: "all", branch: "all", staffPage: 0 };
  const STAFF_PAGE_SIZE = 2;

  function directoryPager(type, page, pages) {
    if (pages <= 1) return "";
    return (
      '<div class="directory-pager"><button type="button" class="secondary" data-page="' +
      type +
      '" data-direction="-1" aria-label="Previous page"' +
      (page === 0 ? " disabled" : "") +
      '><i class="fa-solid fa-chevron-left" aria-hidden="true"></i></button><span>' +
      (page + 1) +
      " / " +
      pages +
      '</span><button type="button" class="secondary" data-page="' +
      type +
      '" data-direction="1" aria-label="Next page"' +
      (page === pages - 1 ? " disabled" : "") +
      '><i class="fa-solid fa-chevron-right" aria-hidden="true"></i></button></div>'
    );
  }

  function employeeRow(employee, branchName) {
    const initials = employee.name
      .trim()
      .split(/\s+/)
      .slice(0, 2)
      .map((part) => part[0])
      .join("")
      .toUpperCase();
    const email = /^[^\s@<>]+@[^\s@<>]+\.[^\s@<>]+$/.test(employee.email || "")
      ? '<a href="mailto:' +
        html(
          encodeURIComponent(employee.email) +
            "?subject=" +
            encodeURIComponent(companyName + " · " + branchName) +
            "&body=" +
            encodeURIComponent(
              "Hi " +
                employee.name +
                ",\n\nI’m reaching out about your assignment for " +
                branchName +
                ".\n\n",
            ),
        ) +
        '">' +
        html(employee.email) +
        "</a>"
      : "";
    const phone = employee.phone ? html(employee.phone) : "";
    const contacts = [email, phone].filter(Boolean).join("<br>");
    const credentials = [
      employee.languages,
      isQualificationImage(employee.qualificationImage)
        ? "Qualification image attached"
        : employee.qualifications,
    ]
      .filter(Boolean)
      .map(html)
      .join("<br>");
    return (
      '<tr><th scope="row"><span class="directory-person"><span class="employee-initials" aria-hidden="true">' +
      html(initials) +
      "</span><span><strong>" +
      html(employee.name) +
      "</strong><small>" +
      html(employee.role || "") +
      (employee.example ? " · Example profile" : "") +
      "</small></span></span></th><td>" +
      (contacts || "—") +
      "</td><td>" +
      (credentials || "—") +
      '</td><td><button class="secondary employee-edit" data-employee="' +
      html(employee.id) +
      '" aria-label="Edit ' +
      html(employee.name) +
      '" title="Edit employee"><i class="fa-solid fa-pen" aria-hidden="true"></i></button></td></tr>'
    );
  }

  function serviceCategory(type) {
    return categories.find((category) => category.types.some(([id]) => id === type));
  }

  function renderEmployeeRoster() {
    const target = get("employee-groups");
    if (!target) return;
    const staff = readStaff();
    get("employee-total").textContent = employeeCount(staff.length);
    const category = categories.find(({ id }) => id === employeeDirectory.group);
    const branch = category?.types.find(([id]) => id === employeeDirectory.branch);
    if (!branch) {
      target.innerHTML =
        '<p class="card employee-empty">' +
        (category
          ? "Choose a service branch to see its employees."
          : "Choose a category and service branch to see the employees.") +
        "</p>";
      return;
    }

    const services = readServices().filter((service) => service.category === branch[0]);
    const query = employeeDirectory.query.trim().toLocaleLowerCase();
    const employees = staff
      .filter((employee) => {
        const assignedServices = services.filter((service) => assignedIds(service).includes(employee.id));
        const belongs =
          (employee.serviceBranches || employee.serviceCategories || []).includes(branch[0]) ||
          assignedServices.length > 0;
        return (
          belongs &&
          [employee.name, employee.role, branch[1], ...assignedServices.map(({ title }) => title)].some(
            (value) =>
              String(value || "")
                .toLocaleLowerCase()
                .includes(query),
          )
        );
      })
      .sort((a, b) => a.name.localeCompare(b.name));
    const pages = Math.max(1, Math.ceil(employees.length / STAFF_PAGE_SIZE));
    const page = Math.max(0, Math.min(employeeDirectory.staffPage, pages - 1));
    employeeDirectory.staffPage = page;
    const rows = employees.slice(page * STAFF_PAGE_SIZE, (page + 1) * STAFF_PAGE_SIZE);
    target.innerHTML =
      '<section class="card directory-roster" aria-label="Employees in selected service branch"><header class="employee-group-head"><div><h2>' +
      html(branch[1]) +
      "</h2><p>" +
      employeeCount(employees.length) +
      "</p></div></header>" +
      (rows.length
        ? '<div class="directory-table-wrap"><table class="directory-table"><thead><tr><th scope="col">Employee</th><th scope="col">Contact</th><th scope="col">Languages &amp; qualifications</th><th scope="col"><span class="sr-only">Edit</span></th></tr></thead><tbody>' +
          rows.map((employee) => employeeRow(employee, branch[1])).join("") +
          "</tbody></table></div>" +
          directoryPager("staffPage", page, pages)
        : '<p class="employee-empty">' +
          (query
            ? "No employees match this search."
            : "No employees are assigned to this service branch yet.") +
          "</p>") +
      "</section>";
  }

  function renderEmployees() {
    view.innerHTML = window.RoamlyTeamEditor.directoryToolbar(
      '<button data-employee=""><i class="fa-solid fa-plus" aria-hidden="true"></i> Add employee</button>',
      employeeDirectory.query,
      "Name, role, or service",
    );
    const filter = get("employee-filter");
    const branchFilter = get("employee-branch");
    function syncBranchFilter() {
      const category = categories.find(({ id }) => id === employeeDirectory.group);
      branchFilter.disabled = !category;
      branchFilter.innerHTML = category
        ? '<option value="all">Choose a service branch</option>' +
          category.types
            .map(([id, name]) => '<option value="' + id + '">' + html(name) + "</option>")
            .join("")
        : '<option value="all">Choose a main category first</option>';
      branchFilter.value = employeeDirectory.branch;
    }
    filter.value = employeeDirectory.group;
    syncBranchFilter();
    filter.addEventListener("change", () => {
      Object.assign(employeeDirectory, { group: filter.value, branch: "all", staffPage: 0 });
      syncBranchFilter();
      renderEmployeeRoster();
    });
    branchFilter.addEventListener("change", () => {
      Object.assign(employeeDirectory, { branch: branchFilter.value, staffPage: 0 });
      renderEmployeeRoster();
    });
    get("employee-search").addEventListener("input", (event) => {
      Object.assign(employeeDirectory, { query: event.target.value, staffPage: 0 });
      renderEmployeeRoster();
    });
    renderEmployeeRoster();
  }

  function employeeChoices(staff, service) {
    const members = [...staff].sort((a, b) => a.name.localeCompare(b.name));
    const assigned = assignedIds(service);
    return (
      '<details class="team-picker" data-team-picker><summary>Assigned employees <span data-team-count></span></summary>' +
      '<div class="team-picker-body"><label>Search employees<input type="search" data-team-search placeholder="Name or role"></label>' +
      '<label class="choice team-picker-select-all"><input type="checkbox" data-team-all> Select all shown</label><div class="team-picker-list" aria-label="Employees to assign">' +
      (members
        .map(
          (employee) =>
            '<label class="choice" data-team-member data-search="' +
            html((employee.name + " " + (employee.role || "")).toLocaleLowerCase()) +
            '"><input type="checkbox" name="employee" value="' +
            html(employee.id) +
            '"' +
            (assigned.includes(employee.id) ? " checked" : "") +
            "><span>" +
            html(employee.name) +
            "<small>" +
            html(employee.role || "") +
            "</small></span></label>",
        )
        .join("") || '<p class="muted">Add an employee in the company directory first.</p>') +
      "</div><p data-team-empty hidden>No employees match.</p></div></details>"
    );
  }

  function connectTeamPicker(category, staff) {
    const picker = form.querySelector("[data-team-picker]");
    const search = picker.querySelector("[data-team-search]");
    const selectAll = picker.querySelector("[data-team-all]");
    const rows = [...picker.querySelectorAll("[data-team-member]")].map((row) => ({
      row,
      input: row.querySelector("input"),
    }));
    const categoryControl = form.querySelector('select[name="category"]');
    function refresh() {
      const branch = categoryControl?.value || category;
      const eligible = new Set(
        staff
          .filter((employee) =>
            (employee.serviceBranches || employee.serviceCategories || []).includes(branch),
          )
          .map(({ id }) => id),
      );
      const query = search.value.trim().toLocaleLowerCase();
      for (const { row, input } of rows) {
        row.hidden =
          (eligible.size > 0 && !eligible.has(input.value) && !input.checked) ||
          !row.dataset.search.includes(query);
      }
      const visible = rows.filter(({ row }) => !row.hidden);
      const checked = visible.filter(({ input }) => input.checked).length;
      selectAll.checked = visible.length > 0 && checked === visible.length;
      selectAll.indeterminate = checked > 0 && checked < visible.length;
      selectAll.disabled = !visible.length;
      picker.querySelector("[data-team-count]").textContent =
        rows.filter(({ input }) => input.checked).length + " selected";
      picker.querySelector("[data-team-empty]").hidden = !rows.length || visible.length > 0;
      return visible;
    }
    search.addEventListener("input", refresh);
    categoryControl?.addEventListener("change", refresh);
    picker.addEventListener("change", (event) => {
      if (event.target === selectAll) {
        const shouldCheck = selectAll.checked;
        for (const { row, input } of rows) if (!row.hidden) input.checked = shouldCheck;
      }
      refresh();
    });
    refresh();
  }

  const serviceView = { query: "", type: "all", status: "all", page: 0 };
  const SERVICE_ROWS = 4;
  const teamCount = (service, staff) => staff.filter(({ id }) => assignedIds(service).includes(id)).length;

  function offerPager(page, pages, attribute = "offer-page") {
    if (pages <= 1) return "";
    const start = Math.max(0, Math.min(page - 1, pages - 3));
    const indexes = [
      ...new Set([
        0,
        ...Array.from({ length: Math.min(3, pages) }, (_, index) => start + index),
        pages - 1,
      ]),
    ];
    return (
      '<nav class="directory-pager numbered-pager" aria-label="Offer pages">' +
      indexes
        .map(
          (index, position) =>
            (position && index - indexes[position - 1] > 1 ? '<span aria-hidden="true">…</span>' : "") +
            '<button type="button" class="secondary" data-' +
            attribute +
            '="' +
            index +
            '" aria-label="Page ' +
            (index + 1) +
            '"' +
            (page === index ? ' aria-current="page"' : "") +
            ">" +
            (index + 1) +
            "</button>",
        )
        .join("") +
      "</nav>"
    );
  }

  function renderOfferList(group, container) {
    const staff = readStaff();
    const query = serviceView.query.trim().toLocaleLowerCase();
    const offers = readServices()
      .filter((service) => {
        const category = serviceCategory(service.category);
        if ((category?.id || "adventure") !== group.id) return false;
        if (serviceView.type !== "all" && serviceView.type !== service.category) return false;
        if (serviceView.status === "published" && service.published === false) return false;
        if (serviceView.status === "draft" && service.published !== false) return false;
        return [service.title, service.location, service.serviceArea, service.serviceType].some((value) =>
          String(value || "")
            .toLocaleLowerCase()
            .includes(query),
        );
      })
      .sort((a, b) => a.title.localeCompare(b.title));
    const pages = Math.max(1, Math.ceil(offers.length / SERVICE_ROWS));
    serviceView.page = Math.max(0, Math.min(serviceView.page, pages - 1));
    const rows = offers.slice(serviceView.page * SERVICE_ROWS, (serviceView.page + 1) * SERVICE_ROWS);
    container.innerHTML =
      '<div class="service-results-heading"><strong>' +
      offers.length +
      " " +
      (offers.length === 1 ? "offer" : "offers") +
      "</strong></div>" +
      (rows.length
        ? '<div class="directory-table-wrap"><table class="directory-table service-table"><thead><tr><th scope="col">Service</th><th scope="col">Price</th><th scope="col">Team</th><th scope="col">Status</th><th scope="col"><span class="sr-only">Actions</span></th></tr></thead><tbody>' +
          rows
            .map((service) => {
              const count = teamCount(service, staff);
              const type =
                group.types.find(([id]) => id === service.category)?.[1] || "Choose a service type";
              return (
                '<tr><th scope="row"><strong>' +
                html(service.title) +
                "</strong><small>" +
                html(type) +
                (service.location || service.serviceArea
                  ? " · " + html(service.location || service.serviceArea)
                  : "") +
                "</small></th><td>" +
                (Number(service.price) > 0
                  ? html(formatServicePrice(service)) + " <small>per person</small>"
                  : "—") +
                '</td><td><button type="button" class="secondary" data-team="' +
                html(service.id) +
                '" aria-label="Manage team for ' +
                html(service.title) +
                '"><span class="employee-count' +
                (count === 0 ? " employee-count--empty" : "") +
                '">' +
                count +
                "</span></button></td><td>" +
                (service.published === false ? "Draft" : "Published") +
                '</td><td><button type="button" class="secondary employee-edit" data-type="' +
                html(service.category) +
                '" data-service="' +
                html(service.id) +
                '" aria-label="Edit ' +
                html(service.title) +
                '"><i class="fa-solid fa-pen" aria-hidden="true"></i></button></td></tr>'
              );
            })
            .join("") +
          "</tbody></table></div>" +
          offerPager(serviceView.page, pages)
        : '<p class="employee-empty">' +
          (query || serviceView.type !== "all" || serviceView.status !== "all"
            ? "No services match these filters."
            : "Add your first service in this category.") +
          "</p>");
  }

  function formatServicePrice(service) {
    return platform.formatOfferPrice(service.price, service.currency);
  }

  function renderServices(group) {
    if (serviceView.category !== group.id)
      Object.assign(serviceView, { category: group.id, query: "", type: "all", status: "all", page: 0 });
    view.innerHTML =
      '<section class="card employee-toolbar service-toolbar"><div class="employee-toolbar-head"><div><h2>Services</h2>' +
      "<p>" +
      html(group.name) +
      '</p></div><button data-type="' +
      group.types[0][0] +
      '" data-service=""><i class="fa-solid fa-plus" aria-hidden="true"></i> Add service</button></div>' +
      '<div class="employee-filters service-filters"><label class="employee-search">Search services<span class="employee-search-field"><i class="fa-solid fa-magnifying-glass" aria-hidden="true"></i><input id="offer-search" type="search" placeholder="Name, type, or location" value="' +
      html(serviceView.query) +
      '"></span></label>' +
      '<label>Service type<select id="offer-type"><option value="all">All services</option>' +
      group.types
        .map(([id, name]) => '<option value="' + html(id) + '">' + html(name) + "</option>")
        .join("") +
      '</select></label><label>Status<select id="offer-status"><option value="all">All statuses</option><option value="published">Published</option><option value="draft">Draft</option></select></label></div></section><section class="card offer-results" id="offer-results"></section>';
    for (const [id, key, event] of [
      ["offer-search", "query", "input"],
      ["offer-type", "type", "change"],
      ["offer-status", "status", "change"],
    ]) {
      const input = get(id);
      if (!input) continue;
      input.value = serviceView[key];
      input.addEventListener(event, () => {
        serviceView[key] = input.value;
        serviceView.page = 0;
        renderOfferList(group, get("offer-results"));
      });
    }
    renderOfferList(group, get("offer-results"));
  }

  const locations = new Set(
    window.RoamlyJordanLocations.flatMap(([, , places]) => places.map(([name]) => name)),
  );
  const locationSearchKey = (value) =>
    String(value || "")
      .normalize("NFKD")
      .toLocaleLowerCase()
      .replace(/[\u0300-\u036f\u064B-\u065F\u0640]/g, "")
      .replace(/[أإآ]/g, "ا")
      .replace(/[’']/g, "")
      .trim();

  function offerLocationOptions(current) {
    const selected = locations.has(current) ? current : "";
    return (
      '<div class="offer-location-picker" id="offer-location-picker"><label for="offer-location-search">Location in Jordan</label>' +
      '<input type="search" id="offer-location-search" placeholder="Choose a location" value="' +
      html(selected) +
      '" autocomplete="off" required aria-expanded="false" aria-controls="offer-location-options">' +
      '<input type="hidden" name="location" value="' +
      html(selected) +
      '">' +
      '<div id="offer-location-options" class="offer-location-options" aria-label="Locations in Jordan" tabindex="0" hidden></div></div>'
    );
  }

  function connectLocationPicker() {
    const picker = get("offer-location-picker");
    const search = get("offer-location-search");
    const optionList = get("offer-location-options");
    const value = picker.querySelector('[name="location"]');
    function show(open) {
      optionList.hidden = !open;
      search.setAttribute("aria-expanded", String(open));
    }
    function renderChoices(query) {
      const key = locationSearchKey(query);
      optionList.innerHTML =
        window.RoamlyJordanLocations.map(([category, categoryAr, places]) => {
          const matches = places.filter(([name, nameAr]) =>
            locationSearchKey([name, nameAr, category, categoryAr].join(" ")).includes(key),
          );
          return matches.length
            ? "<section><h3>" +
                html(category) +
                "</h3><ul>" +
                matches
                  .map(
                    ([name, nameAr]) =>
                      '<li><button type="button" data-location="' +
                      html(name) +
                      '"><span>' +
                      html(name) +
                      '</span><small lang="ar" dir="rtl">' +
                      html(nameAr) +
                      "</small></button></li>",
                  )
                  .join("") +
                "</ul></section>"
            : "";
        }).join("") || "<p>No matching locations.</p>";
    }
    search.addEventListener("focus", () => {
      if (!optionList.hidden) return;
      renderChoices(value.value === search.value ? "" : search.value);
      show(true);
    });
    search.addEventListener("click", () => {
      if (optionList.hidden) {
        renderChoices("");
        show(true);
      }
    });
    search.addEventListener("input", () => {
      value.value = "";
      search.setCustomValidity("Choose a location from the list.");
      renderChoices(search.value);
      show(true);
    });
    search.addEventListener("keydown", (event) => {
      if (event.key === "Enter" && !optionList.hidden) event.preventDefault();
      if (event.key === "ArrowDown") {
        event.preventDefault();
        show(true);
        optionList.querySelector("button")?.focus();
      }
    });
    picker.addEventListener("keydown", (event) => {
      if (event.key !== "Escape" || optionList.hidden) return;
      event.preventDefault();
      search.focus();
      show(false);
    });
    // Scrollbar drags can blur the input without transferring focus to an element.
    picker.addEventListener("focusout", (event) => {
      if (event.relatedTarget && !picker.contains(event.relatedTarget)) show(false);
    });
    optionList.addEventListener("click", (event) => {
      const button = event.target.closest("[data-location]");
      if (!button) return;
      value.value = search.value = button.dataset.location;
      search.setCustomValidity("");
      search.focus();
      show(false);
    });
  }

  function serviceTypeOptions(current) {
    const group = categories.find(({ id }) => id === serviceView.category);
    const options = group.types
      .map(
        ([id, name]) =>
          '<option value="' +
          id +
          '"' +
          (id === current ? " selected" : "") +
          ">" +
          html(name) +
          "</option>",
      )
      .join("");
    return (
      '<label>Service type<select name="category" required><option value="" disabled hidden' +
      (group.types.some(([id]) => id === current) ? "" : " selected") +
      ">Choose a service type</option>" +
      options +
      "</select></label>"
    );
  }

  function render() {
    const section = location.hash.slice(1);
    const group = categories.find((item) => item.id === section);
    const staff = readStaff();
    const services = readServices();
    const status = access();
    const current =
      group?.id ||
      (["employees", "messages", "requests", "billing", "community"].includes(section)
        ? section
        : "dashboard");
    const sections = [
      ["dashboard", "Dashboard"],
      ["employees", "Employees"],
      ...categories.map(({ id, name }) => [id, name]),
      ["messages", "Traveler messages"],
      ["requests", "Bookings"],
      ["billing", "Roamly subscription"],
      ["community", "Community mentions"],
    ];
    const icons = [
      "chart-pie",
      "users",
      "person-hiking",
      "utensils",
      "landmark",
      "comments",
      "calendar-check",
      "bell",
    ];
    const seenMentions = new Set(platform.read(seenCommunityKey, []));
    const unreadMentions = communityMentions().filter(({ id }) => !seenMentions.has(id)).length;
    get("navigation").innerHTML = sections
      .filter(([id]) => id !== "billing")
      .map(
        ([id, name], index) =>
          '<a class="admin-nav-link' +
          (current === id ? " active" : "") +
          '" href="#' +
          id +
          '"' +
          (current === id ? ' aria-current="page"' : "") +
          '><i class="fa-solid fa-' +
          icons[index] +
          '" aria-hidden="true"></i><span>' +
          html(name) +
          "</span>" +
          (id === "community" && unreadMentions
            ? '<span class="supplier-unread" aria-label="Unread mentions">' + unreadMentions + "</span>"
            : "") +
          "</a>",
      )
      .join("");
    const billingLink = get("supplierSubscriptionLink");
    if (current === "billing") billingLink.setAttribute("aria-current", "page");
    else billingLink.removeAttribute("aria-current");
    get("heading").textContent = sections.find(([id]) => id === current)[1];
    get("status").textContent = status;
    get("status").closest(".live-pill").dataset.status = status === "Active" ? "active" : "pending";

    if (current === "messages") return renderMessages();
    if (current === "requests") return renderBookingRequests();
    if (current === "billing") return renderBilling(status);
    if (current === "community") return renderCommunity();
    if (current === "dashboard") {
      view.innerHTML =
        '<section class="dashboard-hero"><div class="dashboard-hero__content"><span class="hero-eyebrow"><span class="hero-eyebrow__spark"></span> ROAMLY SUPPLIER STUDIO</span><h1>Welcome, ' +
        html(account.name) +
        '</h1><p>Manage your services, teams, and traveler bookings from one place.</p><div class="hero-actions"><a class="btn-hero-primary" href="#adventure"><i class="fa-solid fa-compass"></i> Manage services</a><span class="hero-status"><span class="live-dot"></span> ' +
        html(status) +
        '</span></div></div><div class="hero-orbit" aria-hidden="true"><span class="orbit orbit--one"></span><span class="orbit orbit--two"></span><span class="orbit-core"><i class="fa-solid fa-compass"></i></span><span class="orbit-star orbit-star--one"><i class="fa-solid fa-plane"></i></span><span class="orbit-star orbit-star--two"><i class="fa-solid fa-mountain-sun"></i></span></div></section>' +
        '<details class="roamly-ai-preview"><summary>AI service assistant</summary><p>Draft an experience description or summarize a coordination request before you respond.</p><small>AI connection pending</small></details>' +
        '<div class="stats-grid">' +
        [
          [services.filter((item) => item.published).length, "Published services", "compass", "amber"],
          [staff.length, "Employees", "users", "purple"],
          [confirmedBookings().length, "Bookings", "inbox", "sky"],
          [categories.length, "Categories", "layer-group", "emerald"],
        ]
          .map(
            ([count, label, icon, color]) =>
              '<article class="card stat-card"><div><div class="stat-label">' +
              (label === "Bookings" ? '<a href="#requests">Bookings</a>' : label) +
              '</div><div class="stat-val">' +
              count +
              '</div></div><div class="stat-icon icon-' +
              color +
              '"><i class="fa-solid fa-' +
              icon +
              '" aria-hidden="true"></i></div></article>',
          )
          .join("") +
        '</div><div class="bar"><h2>Service categories</h2></div><div class="grid">' +
        categories
          .map(
            ({ id, name, types }) =>
              '<a class="card category" href="#' +
              id +
              '"><h3>' +
              html(name) +
              '</h3><span class="muted">' +
              types.map(([, type]) => html(type)).join(" · ") +
              "</span></a>",
          )
          .join("") +
        "</div>";
      return;
    }
    if (current === "employees") return renderEmployees();
    renderServices(group);
  }

  function updateEmployeeAssignments(id, selectedServices, staff) {
    const members = new Map(staff.map((employee) => [employee.id, employee]));
    const services = allServices();
    let changed = false;
    const updated = services.map((service) => {
      if (service.supplierId !== account.id) return service;
      const currentIds = assignedIds(service);
      const isSelected = selectedServices.has(service.id);
      if (!isSelected && !currentIds.includes(id)) return service;
      const employeeIds = isSelected
        ? [...new Set([...currentIds, id])]
        : currentIds.filter((memberId) => memberId !== id);
      const team = (service.team || []).filter((member) => member.employeeId !== id);
      const member = members.get(id);
      if (isSelected && member)
        team.push({ employeeId: id, name: member.name, role: member.role, languages: member.languages });
      changed = true;
      return { ...service, employeeIds, teamMemberIds: employeeIds, team };
    });
    if (changed) platform.write(serviceKey, updated);
  }

  const field = (name, label, value, options = "") =>
    "<label>" + label + '<input name="' + name + '" value="' + html(value) + '" ' + options + "></label>";
  let clearMediaPreview = () => {};
  const imageTypes = new Set(["image/jpeg", "image/png", "image/webp"]);
  const videoTypes = new Set(["video/mp4", "video/webm"]);

  function offerMediaFields() {
    return (
      '<fieldset class="offer-media-fields"><legend>Photos and video (optional)</legend>' +
      '<label for="offer-media-input">Add photos or videos</label><input id="offer-media-input" type="file" multiple ' +
      'accept="image/jpeg,image/png,image/webp,video/mp4,video/webm" aria-describedby="offer-media-help">' +
      '<p id="offer-media-help" class="muted">Up to 6 files. Photos up to 5 MB and videos up to 30 MB.</p>' +
      '<div id="offer-media-preview"></div><ul id="offer-media-files"></ul></fieldset>'
    );
  }

  function connectOfferMedia(service) {
    const input = get("offer-media-input");
    const list = get("offer-media-files");
    const preview = get("offer-media-preview");
    editing.media = Array.isArray(service.media) ? [...service.media] : [];
    function refresh() {
      clearMediaPreview();
      preview.replaceChildren();
      clearMediaPreview = window.RoamlyOfferMedia.attach(preview, editing.media);
      list.innerHTML = editing.media
        .map(
          ({ id, name }) =>
            "<li><span>" +
            html(name) +
            "</span>" +
            '<button type="button" class="secondary" data-remove-offer-media="' +
            html(id) +
            '" aria-label="Remove ' +
            html(name) +
            '">×</button></li>',
        )
        .join("");
    }
    input.addEventListener("change", () => {
      const files = [...input.files];
      input.value = "";
      if (
        editing.media.length + files.length > 6 ||
        files.some(
          (file) =>
            !(
              (imageTypes.has(file.type) && file.size <= 5 * 1024 * 1024) ||
              (videoTypes.has(file.type) && file.size <= 30 * 1024 * 1024)
            ),
        )
      ) {
        get("editor-feedback").textContent =
          "Choose up to 6 JPG, PNG, WebP, MP4, or WebM files within the size limits.";
        return;
      }
      get("editor-feedback").textContent = "";
      editing.media.push(...files.map((file) => ({ id: crypto.randomUUID(), name: file.name, file })));
      refresh();
    });
    list.addEventListener("click", (event) => {
      const button = event.target.closest("[data-remove-offer-media]");
      if (!button) return;
      editing.media = editing.media.filter(({ id }) => id !== button.dataset.removeOfferMedia);
      refresh();
      input.focus();
    });
    refresh();
  }

  let editing;
  view.addEventListener("click", (event) => {
    const button = event.target.closest("button");
    if (!button) return;
    const page = button.dataset.page;
    if (button.dataset.bookingPage !== undefined) {
      bookingView.page = Number(button.dataset.bookingPage);
      renderBookingRows();
      get("booking-results").querySelector('[aria-current="page"]')?.focus();
      return;
    }
    if (button.dataset.offerPage !== undefined) {
      serviceView.page = Number(button.dataset.offerPage);
      const group = categories.find(({ id }) => id === serviceView.category);
      renderOfferList(group, get("offer-results"));
      get("offer-results").querySelector('[aria-current="page"]')?.focus();
      return;
    }
    if (page === "staffPage") {
      employeeDirectory[page] += Number(button.dataset.direction);
      renderEmployeeRoster();
      view.querySelector("[data-page=staffPage]:not(:disabled)")?.focus();
      return;
    }
    if (button.dataset.deleteChat) {
      const request = visibleChatRequests().find((item) => item.id === button.dataset.deleteChat);
      if (!request) return;
      chatDeleteDialog.dataset.threadId = request.id;
      get("delete-traveler-chat-title").textContent =
        "Delete chat with " + (request.travelerName || "this traveler") + "?";
      chatDeleteDialog.showModal();
      return;
    }
    if (button.dataset.thread || button.hasAttribute("data-chat-back")) {
      chat.selected = button.dataset.thread || "";
      renderMessages();
      get(chat.selected ? "traveler-chat-reply" : "traveler-chat-search")?.focus();
      return;
    }
    const staff = readStaff();
    get("editor-delete").hidden = true;
    get("editor-delete").textContent = "Remove employee";
    get("editor-save").textContent = "Save";
    get("editor-save").disabled = false;
    get("editor-save").value = "";
    get("editor-feedback").textContent = "";
    if (button.dataset.team) {
      const service = readServices().find(({ id }) => id === button.dataset.team);
      if (!service) return;
      editing = { kind: "team", id: service.id };
      get("editor-title").textContent = "Assign team · " + service.title;
      get("fields").innerHTML = employeeChoices(staff, service);
      connectTeamPicker(service.category, staff);
      form.querySelector("[data-team-picker]").open = true;
    } else if (button.hasAttribute("data-employee")) {
      const employee = staff.find(({ id }) => id === button.dataset.employee) || {
        serviceBranches: serviceCategory(employeeDirectory.branch) ? [employeeDirectory.branch] : [],
      };
      editing = { kind: "employee", id: employee.id };
      get("editor-title").textContent = employee.id ? "Edit employee" : "Add employee";
      get("fields").innerHTML = employeeForm(employee);
      renderLanguagePicker(
        String(employee.languages || "")
          .split(/[,;|]/)
          .map((item) => item.trim())
          .filter(Boolean),
      );
      get("editor-delete").hidden = !employee.id;
    } else if (button.dataset.type) {
      const service = readServices().find(({ id }) => id === button.dataset.service) || {};
      const currency = platform.displayCurrency();
      editing = { kind: "service", id: service.id, currency };
      const canPublish = access() === "Active";
      get("editor-save").textContent = "Publish service";
      get("editor-save").disabled = !canPublish;
      get("editor-delete").hidden = !service.id;
      get("editor-delete").textContent = "Remove service";
      get("editor-title").textContent = service.id ? "Edit service & team" : "Add service";
      get("fields").innerHTML =
        field("title", "Service name", service.title, "required maxlength=100") +
        '<div class="employee-detail-grid service-detail-grid">' +
        serviceTypeOptions(service.category || (serviceView.type !== "all" ? serviceView.type : "")) +
        offerLocationOptions(service.location || service.serviceArea) +
        "</div>" +
        field(
          "price",
          "Price per person",
          service.price
            ? platform
                .convertOfferPrice(service.price, service.currency, currency.code)
                .toFixed(currency.digits)
            : "",
          "required type=number min=0.001 max=100000 step=any",
        ) +
        '<p class="offer-currency">' +
        html(currency.code) +
        " · Account currency</p>" +
        '<label>Description<textarea name="description" rows="3" required maxlength="1000">' +
        html(service.description) +
        "</textarea></label>" +
        '<details class="roamly-ai-preview"><summary>AI description assistant</summary><p>Use the experience name, location and branch to draft a description when AI is connected. You can write or edit the description above.</p></details>' +
        window.RoamlyCooking.editor(service.hostedCooking) +
        offerMediaFields() +
        employeeChoices(staff, service) +
        (canPublish ? "" : '<p class="muted">An active subscription is required to publish.</p>');
      const category = form.elements.category;
      const cooking = form.querySelector("[data-hosted-cooking]");
      const updateCooking = () => {
        cooking.hidden = cooking.disabled = category.value !== "cooking";
      };
      category.addEventListener("change", updateCooking);
      updateCooking();
      connectLocationPicker();
      connectOfferMedia(service);
      connectTeamPicker(service.category || "", staff);
      form.querySelector("[data-team-picker]").open = true;
    } else return;
    dialog.showModal();
  });

  form.addEventListener("click", (event) => {
    const tab = event.target.closest("[data-employee-pane]");
    if (tab) showEmployeePane(tab.dataset.employeePane);
  });
  form.addEventListener(
    "invalid",
    (event) => {
      if (event.target.closest("#employee-details-pane")) showEmployeePane("details");
    },
    true,
  );

  form.addEventListener("submit", async (event) => {
    event.preventDefault();
    if (access() === "Signed out") return location.reload();
    get("editor-feedback").textContent = "";
    const data = new FormData(form);
    const getValue = (name) => String(data.get(name) || "").trim();
    const id = editing.id || crypto.randomUUID();
    if (editing.kind === "delete-service") {
      const offer = readServices().find((item) => item.id === id);
      platform.write(
        serviceKey,
        allServices().filter((item) => item.id !== id || item.supplierId !== account.id),
      );
      if (offer?.media?.length)
        window.RoamlyOfferMedia.remove(offer.media.map(({ id }) => id)).catch(() => {});
    } else if (editing.kind === "delete-employee") {
      const staff = readStaff();
      if (!staff.some((employee) => employee.id === id)) return;
      const remaining = staff.filter((employee) => employee.id !== id);
      updateEmployeeAssignments(id, new Set(), remaining);
      platform.write(staffKey, remaining);
      const legacyKey = "roamly-supplier-employees";
      const legacy = platform.read(legacyKey, []);
      if (legacy.some((employee) => employee.id === id && employee.supplierId === account.id)) {
        platform.write(
          legacyKey,
          legacy.filter((employee) => employee.id !== id || employee.supplierId !== account.id),
        );
      }
    } else if (editing.kind === "employee") {
      const staff = readStaff();
      if (!getValue("name")) return;
      const record = Object.fromEntries(["name", "email", "phone"].map((key) => [key, getValue(key)]));
      record.languages = data.getAll("languages").join(", ");
      record.serviceBranches = data.getAll("serviceBranch").filter((id) => serviceCategory(id));
      const selectedServices = new Set(
        readServices()
          .filter((service) => assignedIds(service).includes(id))
          .map(({ id }) => id),
      );
      const previous = staff.find((employee) => employee.id === id);
      if (editing.id && !previous) return;
      const upload = data.get("qualificationImage");
      let qualificationImage = data.has("removeQualificationImage")
        ? ""
        : previous?.qualificationImage || "";
      if (upload?.size) {
        if (!["image/jpeg", "image/png", "image/webp"].includes(upload.type) || upload.size > 1024 * 1024) {
          showEmployeePane("details");
          get("editor-feedback").textContent = "Choose a JPG, PNG, or WebP image up to 1 MB.";
          return;
        }
        const currentEdit = editing;
        get("editor-save").disabled = true;
        try {
          qualificationImage = await readQualificationImage(upload);
        } catch (error) {
          if (editing === currentEdit && dialog.open) get("editor-feedback").textContent = error.message;
          return;
        } finally {
          if (editing === currentEdit) get("editor-save").disabled = false;
        }
        if (editing !== currentEdit || !dialog.open || platform.account()?.id !== account.id) return;
      }
      const updated = { ...previous, id, ...record, qualificationImage, example: false };
      const nextStaff = previous
        ? staff.map((employee) => (employee.id === id ? updated : employee))
        : [...staff, updated];
      try {
        platform.write(staffKey, nextStaff);
      } catch {
        get("editor-feedback").textContent = "Could not save the employee. Browser storage may be full.";
        return;
      }
      updateEmployeeAssignments(id, selectedServices, nextStaff);
    } else if (editing.kind === "team") {
      const members = readStaff().filter((employee) => data.getAll("employee").includes(employee.id));
      const services = allServices();
      const service = services.find((item) => item.id === id && item.supplierId === account.id);
      if (!service) return;
      service.employeeIds = members.map(({ id }) => id);
      service.teamMemberIds = service.employeeIds;
      service.team = members.map(({ id, name, role, languages }) => ({
        employeeId: id,
        name,
        role,
        languages,
      }));
      platform.write(serviceKey, services);
    } else {
      if (access() !== "Active") {
        get("editor-feedback").textContent = "An active subscription is required to publish.";
        return;
      }
      const services = allServices();
      const existing = readServices().find((service) => service.id === id);
      if (editing.id && !existing) return;
      const labels = categories.flatMap((category) => category.types);
      const category = getValue("category");
      const serviceType = labels.find(([type]) => type === category)?.[1];
      if (!serviceType) return;
      const staff = readStaff().filter((employee) => data.getAll("employee").includes(employee.id));
      const place = getValue("location");
      if (!locations.has(place)) {
        get("editor-feedback").textContent = "Choose a location in Jordan from the list.";
        return;
      }
      const inputPrice = Number(getValue("price"));
      const price = Math.round((inputPrice / editing.currency.rate) * 100) / 100;
      if (!getValue("title") || !getValue("description") || price <= 0 || !Number.isFinite(price)) return;
      const labelKey = (value) =>
        String(value || "")
          .trim()
          .toLocaleLowerCase()
          .replace(/\s+/g, " ");
      const duplicate = readServices().some(
        (item) =>
          item.id !== id &&
          item.category === category &&
          labelKey(item.title) === labelKey(getValue("title")) &&
          labelKey(item.location || item.serviceArea) === labelKey(getValue("location")) &&
          Number(item.price) === price &&
          (item.currency || "USD") === "USD",
      );
      if (duplicate) {
        get("editor-feedback").textContent =
          "A service with this name, location, and price already exists in this type.";
        return;
      }
      let hostedCooking = null;
      try {
        if (category === "cooking") hostedCooking = window.RoamlyCooking.read(data);
      } catch (error) {
        get("editor-feedback").textContent = error.message;
        return;
      }
      const currentEdit = editing;
      const media = (editing.media || []).map(({ id, name }) => ({ id, name }));
      const additions = (editing.media || []).filter((item) => item.file);
      if (additions.length) {
        get("editor-save").disabled = true;
        try {
          await window.RoamlyOfferMedia.save(additions);
        } catch {
          if (editing === currentEdit && dialog.open)
            get("editor-feedback").textContent =
              "Could not save the files. Check browser storage and try again.";
          return;
        } finally {
          if (editing === currentEdit) get("editor-save").disabled = access() !== "Active";
        }
        if (editing !== currentEdit || !dialog.open || access() !== "Active") {
          window.RoamlyOfferMedia.remove(additions.map(({ id }) => id)).catch(() => {});
          return;
        }
      }
      const record = {
        ...existing,
        hostedCooking,
        media,
        id,
        supplierId: account.id,
        supplierName: companyName,
        category,
        serviceType,
        title: getValue("title"),
        location: place,
        serviceArea: place,
        description: getValue("description"),
        currency: "USD",
        price,
        priceUnit: "person",
        published: true,
        employeeIds: staff.map(({ id }) => id),
        team: staff.map(({ id, name, role, languages }) => ({ employeeId: id, name, role, languages })),
      };
      const latest = additions.length ? allServices() : services;
      if (editing.id && !latest.some((service) => service.id === id && service.supplierId === account.id)) {
        if (additions.length) window.RoamlyOfferMedia.remove(additions.map(({ id }) => id)).catch(() => {});
        get("editor-feedback").textContent = "This service was removed. Close the editor and try again.";
        return;
      }
      try {
        platform.write(serviceKey, [
          ...latest.filter((service) => service.id !== id || service.supplierId !== account.id),
          record,
        ]);
      } catch {
        if (additions.length) window.RoamlyOfferMedia.remove(additions.map(({ id }) => id)).catch(() => {});
        get("editor-feedback").textContent =
          "Could not publish this service. Check browser storage and try again.";
        return;
      }
      const removed = (existing?.media || []).filter(
        (item) => !media.some((saved) => saved.id === item.id),
      );
      if (removed.length) window.RoamlyOfferMedia.remove(removed.map(({ id }) => id)).catch(() => {});
      if (serviceView.status === "draft") serviceView.status = "all";
    }
    dialog.close();
    get("feedback").textContent =
      editing.kind === "delete-employee"
        ? "Employee removed."
        : editing.kind === "delete-service"
          ? "Service removed."
          : editing.kind === "service"
            ? "Service published."
            : "Changes saved.";
    render();
  });

  get("account-name").textContent = account.name;
  const avatar = get("initials");
  const photo = platform.read("roamlyUserProfile:" + account.email, {}).avatar;
  avatar.textContent = account.name
    .trim()
    .split(/\s+/)
    .slice(0, 2)
    .map((part) => part[0])
    .join("")
    .toUpperCase();
  if (typeof photo === "string" && /^data:image\/[^;]+;base64,[a-z0-9+/=]+$/i.test(photo)) {
    avatar.style.backgroundImage = 'url("' + photo + '")';
    avatar.style.backgroundSize = "cover";
    avatar.style.backgroundPosition = "center";
    avatar.textContent = "";
  }
  const profileToggle = get("supplierProfileToggle");
  const profileMenu = get("supplierProfileMenu");
  function showProfileMenu(open) {
    profileMenu.hidden = !open;
    profileToggle.setAttribute("aria-expanded", String(open));
  }
  profileToggle.addEventListener("click", () => showProfileMenu(profileMenu.hidden));
  get("supplierSubscriptionLink").addEventListener("click", () => {
    showProfileMenu(false);
    profileToggle.focus();
  });
  document.addEventListener("click", (event) => {
    if (!event.target.closest(".profile-menu-wrap")) showProfileMenu(false);
  });
  document.addEventListener("keydown", (event) => {
    if (event.key === "Escape" && !profileMenu.hidden) {
      showProfileMenu(false);
      profileToggle.focus();
    }
  });
  document.querySelectorAll("[data-logout]").forEach((link) =>
    link.addEventListener("click", () => {
      sessionStorage.removeItem("roamlySignedInEmail");
      localStorage.removeItem("roamlySignedInEmail");
    }),
  );
  dialog.addEventListener("pointerdown", (event) => {
    for (const prefix of ["offer-location", "employee-language"]) {
      const picker = get(prefix + "-picker");
      if (!picker || picker.contains(event.target)) continue;
      get(prefix + "-options").hidden = true;
      get(prefix + "-search").setAttribute("aria-expanded", "false");
    }
  });
  dialog.addEventListener("close", () => clearMediaPreview());
  for (const id of ["cancel", "editor-close"]) get(id).addEventListener("click", () => dialog.close());
  get("editor-delete").addEventListener("click", () => {
    if (editing?.kind === "service") {
      const service = readServices().find((item) => item.id === editing.id);
      if (!service) return;
      editing = { kind: "delete-service", id: service.id };
      get("editor-title").textContent = "Remove " + service.title + "?";
      get("editor-feedback").textContent = "";
      get("fields").textContent =
        "This removes the service from your catalog. Existing bookings and messages are kept.";
      get("editor-delete").hidden = true;
      get("editor-save").disabled = false;
      get("editor-save").textContent = "Remove service";
      get("cancel").focus();
      return;
    }
    const employee = readStaff().find((item) => item.id === editing?.id);
    if (!employee) return;
    editing = { kind: "delete-employee", id: employee.id };
    get("editor-title").textContent = "Remove " + employee.name + "?";
    get("editor-feedback").textContent = "";
    get("fields").textContent =
      "This removes the employee from the company directory and all service teams. Booking history is kept.";
    get("editor-delete").hidden = true;
    get("editor-save").textContent = "Remove employee";
    get("cancel").focus();
  });
  chatDeleteDialog.addEventListener("submit", (event) => {
    event.preventDefault();
    if (event.submitter?.value !== "delete") {
      chatDeleteDialog.close();
      return;
    }
    if (platform.account()?.id !== account.id) return location.reload();
    const id = chatDeleteDialog.dataset.threadId;
    if (!visibleChatRequests().some((request) => request.id === id)) {
      chatDeleteDialog.close();
      return;
    }
    const hidden = hiddenThreads();
    hidden.add(id);
    platform.write(hiddenThreadKey, [...hidden]);
    if (chat.selected === id) chat.selected = "";
    chatDeleteDialog.close();
    renderMessages();
    get("traveler-chat-search").focus();
    get("feedback").textContent = "Chat deleted from your inbox.";
  });
  window.addEventListener("hashchange", render);
  window.addEventListener("storage", render);
  window.addEventListener("pageshow", (event) => {
    if (event.persisted) render();
  });
  render();
})();
