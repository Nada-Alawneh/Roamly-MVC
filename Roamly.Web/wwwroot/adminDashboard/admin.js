/**
 * Roamly Admin Command Hub — Interactions & Logic
 */

/* ---------- 1. DATA SOURCES ---------- */
const bookings = [];
if (window.RoamlyPlatform?.account()?.role !== "admin") {
  const content = document.querySelector("main");
  if (content) content.hidden = true;
  location.replace("../travelerDashboard/sign-in.html");
}
function renderAccountDirectory() {
  const host = document.querySelector("[data-account-directory]");
  if (!host) return;
  const platform = window.RoamlyPlatform;
  const admin = platform?.account();
  host.replaceChildren();
  const status = document.createElement("p");
  if (admin?.role !== "admin") {
    status.textContent = "Sign in with a Roamly administrator account.";
    host.append(status);
    return;
  }
  const query = document.getElementById("account-query").value.trim().toLowerCase();
  const roleFilter = document.getElementById("account-role").value;
  const statusFilter = document.getElementById("account-status").value;
  const accountStatus = (row) =>
    row.suspended ? "suspended" : row.agencyStatus || row.supplierStatus || "approved";
  const accounts = platform
    .read("roamlyLocalAccounts", [])
    .filter((row) => ["admin", "traveler"].includes(row.role) || row.supplierStatus || row.agencyStatus);
  const pending = accounts.filter((row) => accountStatus(row) === "pending").length;
  const badge = document.querySelector("[data-pending-count]");
  badge.textContent = pending;
  badge.hidden = !pending;
  document.querySelector("[data-admin-pending]").textContent = pending;
  document.querySelector("[data-admin-travelers]").textContent = accounts.filter(
    (row) => row.role === "traveler" && !row.suspended,
  ).length;
  const list = document.createElement("ul");
  list.className = "admin-account-list";
  const labels = {
    pending: "Pending approval",
    approved: "Approved",
    rejected: "Rejected",
    "needs-information": "Information required",
    suspended: "Suspended",
  };
  const roles = {
    supplier: "Supplier company",
    agency: "Travel agency",
    traveler: "Traveler",
    admin: "Administrator",
  };
  const rank = (row) => Number(accountStatus(row) !== "pending");
  for (const account of accounts.sort((a, b) => rank(a) - rank(b))) {
    const state = accountStatus(account);
    if (
      (roleFilter !== "all" && account.role !== roleFilter) ||
      (statusFilter !== "all" && state !== statusFilter) ||
      ![
        account.name,
        account.email,
        account.businessName,
        account.agencyLicense,
        account.supplierRegistration,
      ]
        .join(" ")
        .toLowerCase()
        .includes(query)
    )
      continue;
    if (!["admin", "traveler"].includes(account.role) && !account.supplierStatus && !account.agencyStatus)
      continue;
    const row = document.createElement("li");
    row.className = "admin-account-row";
    const label = document.createElement("div");
    label.className = "admin-account-detail";
    const name = document.createElement("strong");
    name.textContent = account.businessName || account.name;
    const details = document.createElement("small");
    details.textContent = [
      roles[account.role],
      account.email,
      account.supplierRegistration || account.agencyLicense,
    ]
      .filter(Boolean)
      .join(" · ");
    label.append(name, details);
    if (state === "approved" && ["supplier", "agency"].includes(account.role)) {
      const activation = document.createElement("small");
      activation.className = "admin-account-activation";
      const registration = platform.partnerRegistered(account.role, account.email);
      const subscribed = platform.partnerOnboardingPaid(account);
      activation.textContent = subscribed
        ? account.mustChangePassword
          ? "Paid · password setup pending"
          : "Active subscription"
        : registration
          ? "Registration paid · subscription required"
          : "Awaiting registration and subscription payment";
      label.append(activation);
    }
    if (account.agencyApplicationReply || account.agencyReviewNote) {
      const note = document.createElement("small");
      note.textContent = [account.agencyReviewNote, account.agencyApplicationReply]
        .filter(Boolean)
        .join(" · ");
      label.append(note);
    }
    const chip = document.createElement("span");
    chip.className = "admin-review-state";
    chip.dataset.state = state;
    chip.textContent = account.role === "traveler" && state === "approved" ? "Active" : labels[state];
    const actions = document.createElement("div");
    actions.className = "admin-account-actions";
    row.append(label, chip, actions);
    if (account.role !== "admin") {
      const button = document.createElement("button");
      button.type = "button";
      button.textContent = account.suspended ? "Restore access" : "Suspend";
      button.onclick = () => {
        if (platform.account()?.role !== "admin") return;
        const accounts = platform.read("roamlyLocalAccounts", []);
        const current = accounts.find((entry) => entry.id === account.id && entry.role !== "admin");
        if (!current || !confirm(button.textContent + " access for " + current.email + "?")) return;
        current.suspended = !current.suspended;
        platform.write("roamlyLocalAccounts", accounts);
        renderAccountDirectory();
      };
      actions.append(button);
    }
    const statusField = account.role === "agency" ? "agencyStatus" : "supplierStatus";
    if (state === "pending") {
      for (const decision of account.role === "agency"
        ? ["approved", "rejected", "needs-information"]
        : ["approved", "rejected"]) {
        const action = document.createElement("button");
        action.type = "button";
        action.textContent =
          decision === "needs-information"
            ? "Request agency information"
            : (decision === "approved" ? "Approve " : "Reject ") +
              (account.role === "agency" ? "agency" : "supplier");
        action.onclick = () => {
          if (platform.account()?.role !== "admin") return;
          const accounts = platform.read("roamlyLocalAccounts", []);
          const application = accounts.find(
            (entry) => entry.id === account.id && !entry.suspended && entry[statusField] === "pending",
          );
          if (!application) return;
          if (decision === "needs-information") {
            const note = window.prompt("What information should the office provide?")?.trim();
            if (!note) return;
            application.agencyReviewNote = note.slice(0, 500);
          }
          application[statusField] = decision;
          platform.write("roamlyLocalAccounts", accounts);
          renderAccountDirectory();
        };
        action.dataset.decision = decision;
        actions.append(action);
      }
    }
    list.append(row);
  }
  if (list.childElementCount) host.append(list);
  else {
    status.textContent = "No accounts match your filters.";
    host.append(status);
  }
}

function renderPlanReceipts() {
  const platform = window.RoamlyPlatform;
  const host = document.querySelector("[data-plan-receipts]");
  if (!host || platform.account()?.role !== "admin") return;
  host.replaceChildren();
  const status = document.querySelector("[data-plan-totals]");
  const receipts = platform.read("roamlySubscriptionReceipts", []);
  const amounts = new Map();
  for (const receipt of receipts) {
    const group =
      (receipt.kind === "registration"
        ? receipt.role + " registrations"
        : receipt.plan === "supplier-starter"
          ? "supplier registrations"
          : (receipt.role || (receipt.plan === "supplier" ? "supplier" : "traveler")) + " subscriptions") +
      ":" +
      receipt.currency;
    amounts.set(group, (amounts.get(group) || 0) + receipt.amountCents);
  }
  status.textContent = amounts.size
    ? [...amounts]
        .map(([group, cents]) => {
          const [label, currency] = group.split(":");
          return (
            label +
            " · " +
            new Intl.NumberFormat(undefined, { style: "currency", currency }).format(cents / 100)
          );
        })
        .join(" / ")
    : "No subscription receipts yet.";
  const list = document.createElement("ul");
  list.className = "admin-account-list";
  for (const receipt of [...receipts].sort((a, b) =>
    String(b.createdAt).localeCompare(String(a.createdAt)),
  )) {
    const row = document.createElement("li");
    row.className = "admin-account-row";
    const title = document.createElement("strong");
    title.textContent = platform.plans[receipt.plan]?.name || receipt.plan;
    const details = document.createElement("small");
    details.textContent = [receipt.email, receipt.createdAt?.slice(0, 10), receipt.id]
      .filter(Boolean)
      .join(" · ");
    const price = document.createElement("span");
    price.className = "admin-review-state";
    price.textContent = new Intl.NumberFormat(undefined, {
      style: "currency",
      currency: receipt.currency,
    }).format(receipt.amountCents / 100);
    row.append(title, details, price);
    list.append(row);
  }
  host.append(list);
}
function syncSupplierBookings() {
  const records = window.RoamlyPlatform ? RoamlyPlatform.ledger() : [];
  const paymentLabels = {
    "Paid (demo)": "Payment recorded",
    "Awaiting group payment (demo)": "Awaiting group shares",
  };
  const format = (cents) =>
    new Intl.NumberFormat(undefined, { style: "currency", currency: "USD" }).format(cents / 100);
  const packageRecords =
    window.RoamlyPlatform?.read("roamly-market-requests", []).filter(
      (r) =>
        r.packagePayment && r.bookingGroupId && !["Cancelled", "Rejected", "Refunded"].includes(r.status),
    ) || [];
  const tripPayments = new Map(
    packageRecords.map((r) => {
      const shares = r.packagePayment.sharesCents;
      const recorded =
        r.payment?.mode === "split" && shares
          ? (r.payment.paidShares || []).reduce((sum, index) => sum + (shares[index] || 0), 0)
          : r.packagePayment.totalCents;
      return [r.bookingGroupId, recorded];
    }),
  );
  const summary = document.querySelector("[data-trip-payment-ledger]");
  if (summary) {
    const collected =
      [...tripPayments.values()].reduce((sum, cents) => sum + cents, 0) +
      records
        .filter((row) => row.settled && !row.packagePayment)
        .reduce((sum, row) => sum + row.financials.grossCents, 0);
    const payable = records.filter((r) => r.settled).reduce((sum, r) => sum + r.financials.netCents, 0);
    const commission = records
      .filter((r) => r.settled)
      .reduce((sum, r) => sum + r.financials.commissionCents, 0);
    const packages = new Map(packageRecords.map((row) => [row.bookingGroupId, row.packagePayment]));
    const essentials = [...packages.values()].reduce(
      (sum, pack) => sum + (pack.essentials || []).reduce((total, item) => total + item.cents, 0),
      0,
    );
    summary.textContent =
      "Payments recorded (preview): " +
      format(collected) +
      " · Estimated trip essentials: " +
      format(essentials) +
      " · Confirmed supplier payables: " +
      format(payable) +
      " · Roamly commission: " +
      format(commission);
  }
  const agencyBookings =
    window.RoamlyPlatform?.read("roamly-agency-requests", []).filter(
      (row) => row.status === "Paid" && !row.isExample,
    ) || [];
  const pendingOrders =
    window.RoamlyPlatform?.read("roamlyOrderPayments", []).filter(
      (order) => !order.confirmed && order.recipients?.length > 1,
    ) || [];
  const jod = (cents) =>
    new Intl.NumberFormat(undefined, { style: "currency", currency: "JOD" }).format(cents / 100);
  const settled = records.filter((row) => row.settled);
  document.querySelector("[data-admin-bookings]").textContent = settled.length + agencyBookings.length;
  const commissions = [format(settled.reduce((sum, row) => sum + row.financials.commissionCents, 0))];
  if (agencyBookings.length)
    commissions.push(jod(agencyBookings.reduce((sum, row) => sum + row.commissionCents, 0)));
  document.querySelector("[data-admin-commission]").textContent = commissions.join(" · ");
  if (summary && agencyBookings.length) {
    summary.textContent +=
      " · Agency payments: " +
      jod(agencyBookings.reduce((sum, row) => sum + row.totalCents, 0)) +
      " · Agency payables: " +
      jod(agencyBookings.reduce((sum, row) => sum + row.netCents, 0)) +
      " · Agency commission: " +
      jod(agencyBookings.reduce((sum, row) => sum + row.commissionCents, 0));
  }
  bookings.splice(
    0,
    bookings.length,
    ...records.map((r) => ({
      name: r.travelerName,
      dest: r.tripContext?.destination || r.destinationCountry || "",
      ref: r.packagePayment?.receiptId || r.id,
      pay: r.packagePayment
        ? [
            r.supplierName || "Supplier",
            r.serviceTitle,
            "Service " + format(r.financials.grossCents),
            "Supplier " + format(r.financials.netCents),
            "Commission " + format(r.financials.commissionCents),
            r.settled ? "Payable" : "Awaiting confirmation or full payment",
          ]
            .filter(Boolean)
            .join(" · ")
        : (r.payment?.mode === "split" ? "Split Bill" : "Pay in Full") +
          " · " +
          (paymentLabels[r.payment?.status] || r.payment?.status || "Unpaid"),
      payBg: "var(--sky-bg)",
      payFg: "var(--sky)",
      status: r.status,
      statBg: "var(--emerald-bg)",
      statFg: "var(--emerald)",
    })),
    ...agencyBookings.map((row) => ({
      name: row.traveler,
      dest: row.title,
      ref: row.id,
      status: "Confirmed",
      pay:
        jod(row.totalCents) +
        " · Office " +
        jod(row.netCents) +
        " · Commission " +
        jod(row.commissionCents),
      payBg: "var(--sky-bg)",
      payFg: "var(--sky)",
      statBg: "var(--emerald-bg)",
      statFg: "var(--emerald)",
    })),
    ...pendingOrders.map((order) => ({
      name: order.owner,
      dest: order.title,
      ref: order.id,
      status: "Awaiting group payment",
      pay: order.paidBy.length + " / " + order.recipients.length + " shares recorded",
      payBg: "var(--sky-bg)",
      payFg: "var(--sky)",
      statBg: "var(--amber-bg)",
      statFg: "var(--amber)",
    })),
  );
}
syncSupplierBookings();
renderAccountDirectory();
renderPlanReceipts();
for (const id of ["account-query", "account-role", "account-status"]) {
  document
    .getElementById(id)
    ?.addEventListener(id === "account-query" ? "input" : "change", renderAccountDirectory);
}
window.addEventListener("storage", (event) => {
  if (event.key === "roamlyLocalAccounts") renderAccountDirectory();
  if (event.key === "roamlySubscriptionReceipts") {
    renderPlanReceipts();
    renderAccountDirectory();
  }
});
window.addEventListener("storage", function (event) {
  if (["roamly-market-requests", "roamly-agency-requests", "roamlyOrderPayments"].includes(event.key)) {
    syncSupplierBookings();
    renderBookings(bookings);
  }
});

const promos = [];

const bookingQuery = { value: "" };
const promoStorageKey = "roamly-admin-promos";
const settingsStorageKey = "roamly-admin-settings";
const profileStorageKey = "roamly-admin-profile";

function escapeHtml(value) {
  return String(value).replace(
    /[&<>"']/g,
    (char) =>
      ({
        "&": "&amp;",
        "<": "&lt;",
        ">": "&gt;",
        '"': "&quot;",
        "'": "&#39;",
      })[char],
  );
}

/* ---------- 2. DYNAMIC RENDERING ---------- */
function renderBookings(list) {
  const tbody = document.getElementById("bookings-tbody");
  if (!tbody) return;

  if (!list.length) {
    tbody.innerHTML = '<tr><td class="empty-state" colspan="6">No bookings match your search.</td></tr>';
    return;
  }

  tbody.innerHTML = list
    .map(
      (b) => `
    <tr>
      <td class="booking-name">${escapeHtml(b.name)}</td>
      <td>${escapeHtml(b.dest)}</td>
      <td class="booking-reference">${escapeHtml(b.ref)}</td>
      <td><span class="badge" style="background:${b.payBg};color:${b.payFg};">${escapeHtml(b.pay)}</span></td>
      <td><span class="badge" style="background:${b.statBg};color:${b.statFg};">${escapeHtml(b.status)}</span></td>
      <td style="text-align:right;">
        <button class="icon-btn" type="button" title="Remove booking" aria-label="Remove booking ${escapeHtml(b.ref)}" data-delete-booking="${escapeHtml(b.ref)}">
          <i class="fa-solid fa-trash-can"></i>
        </button>
      </td>
    </tr>
  `,
    )
    .join("");
}

function renderPrompts() {
  const container = document.getElementById("prompts-body");
  if (!container) return;

  container.textContent =
    window.RoamlyI18n?.translate("No AI activity recorded. The AI connection is pending.") ||
    "No AI activity recorded. The AI connection is pending.";
}

function renderPromos() {
  const container = document.getElementById("promo-grid");
  if (!container) return;

  container.innerHTML = promos
    .map(
      (p) => `
    <div class="promo-card">
      <div style="display:flex;justify-content:space-between;align-items:center;">
        <span class="promo-code">${escapeHtml(p.code)}</span>
        <span class="badge" style="background:var(--emerald-bg);color:var(--emerald);">Active</span>
      </div>
      <p class="promo-desc">${escapeHtml(p.desc)}</p>
      <p class="promo-redemp">Redemptions: ${escapeHtml(p.redemp)}</p>
    </div>
  `,
    )
    .join("");
}

/* ---------- 3. TAB SWITCHING ---------- */
document.querySelector("[data-review-pending]")?.addEventListener("click", () => {
  document.getElementById("account-status").value = "pending";
  renderAccountDirectory();
  switchAdminTab("accounts");
});
const titles = {
  overview: "Dashboard Overview",
  accounts: "Accounts & approvals",
  bookings: "Bookings & payments",
  "ai-monitor": "AI Prompts & Activity Monitor",
  promos: "Promo Codes Management",
  settings: "System Settings",
};

function switchAdminTab(tabId) {
  if (!titles[tabId]) return;
  if (window.location.hash !== `#${tabId}`) history.replaceState(null, "", `#${tabId}`);
  // Hide all tabs & activate the selected one
  document.querySelectorAll(".admin-tab").forEach((el) => el.classList.remove("active"));
  const targetTab = document.getElementById("tab-" + tabId);
  if (targetTab) targetTab.classList.add("active");

  // Update sidebar active link
  document.querySelectorAll(".admin-nav-link").forEach((el) => el.classList.remove("active"));
  const targetNav = document.getElementById("nav-" + tabId);
  document.querySelectorAll(".admin-nav-link").forEach((el) => el.removeAttribute("aria-current"));
  if (targetNav) {
    targetNav.classList.add("active");
    targetNav.setAttribute("aria-current", "page");
  }

  // Update topbar heading
  const titleEl = document.getElementById("admin-page-title");
  if (titleEl && titles[tabId]) titleEl.innerText = titles[tabId];
}

function clearAiCache() {
  try {
    localStorage.removeItem("roamly-ai-cache");
  } catch (error) {
    /* Storage may be unavailable in private browsing. */
  }
  showToast("AI response cache cleared. The next request will refresh results.", "broom");
}

function sendBroadcast() {
  const message = window.prompt("Write the announcement for active travelers:");
  if (!message || !message.trim()) return;
  try {
    localStorage.setItem(
      "roamly-admin-last-broadcast",
      JSON.stringify({ message: message.trim(), createdAt: new Date().toISOString() }),
    );
    showToast("Announcement saved in the dashboard.", "bullhorn");
  } catch (error) {
    showToast("This browser could not save the announcement.", "triangle-exclamation");
  }
}

function downloadBackup() {
  const backup = {
    exportedAt: new Date().toISOString(),
    bookings,
    prompts,
    promos,
    settings: readSettings(),
  };
  const url = URL.createObjectURL(
    new Blob([JSON.stringify(backup, null, 2)], { type: "application/json" }),
  );
  const link = document.createElement("a");
  link.href = url;
  link.download = `roamly-admin-backup-${new Date().toISOString().slice(0, 10)}.json`;
  link.click();
  window.setTimeout(() => URL.revokeObjectURL(url), 1000);
  showToast("Your dashboard backup has been downloaded.", "database");
}

function addPromo() {
  const code = window.prompt("Enter a promo code (for example, ROAM25):");
  if (!code || !code.trim()) return;
  const normalizedCode = code.trim().toUpperCase();
  if (promos.some((promo) => promo.code.toLowerCase() === normalizedCode.toLowerCase())) {
    showToast("That promo code already exists.", "triangle-exclamation");
    return;
  }
  const desc = window.prompt("Describe the offer:");
  if (!desc || !desc.trim()) return;
  promos.unshift({ code: normalizedCode, desc: desc.trim(), redemp: "0 users" });
  persistPromos();
  renderPromos();
  showToast(`${normalizedCode} is now in your promo list.`, "ticket");
}

function persistPromos() {
  try {
    localStorage.setItem(promoStorageKey, JSON.stringify(promos));
  } catch (error) {
    /* Keep the current session usable if storage is unavailable. */
  }
}

function readSettings() {
  try {
    return JSON.parse(localStorage.getItem(settingsStorageKey) || "{}");
  } catch (error) {
    return {};
  }
}

function readAdminProfile() {
  try {
    const profile = JSON.parse(localStorage.getItem(profileStorageKey) || "{}");
    return profile && typeof profile === "object" ? profile : {};
  } catch (error) {
    return {};
  }
}

function updateAdminProfileSummary() {
  const profile = readAdminProfile();
  const name = window.RoamlyPlatform.adminIdentity.name;
  const role = "Administrator";
  const nameEl = document.getElementById("adminProfileName");
  const roleEl = document.getElementById("adminProfileRole");
  const avatarEl = document.getElementById("adminProfileAvatar");
  if (nameEl) nameEl.textContent = name;
  if (roleEl) roleEl.textContent = role;
  if (avatarEl) {
    avatarEl.textContent = name
      .trim()
      .split(/\s+/)
      .slice(0, 2)
      .map((part) => part.charAt(0))
      .join("")
      .toUpperCase();
    if (typeof profile.photo === "string" && /^data:image\/[^;]+;base64,/.test(profile.photo)) {
      avatarEl.style.backgroundImage = `url("${profile.photo}")`;
      avatarEl.classList.add("avatar--photo");
    } else {
      avatarEl.style.backgroundImage = "";
      avatarEl.classList.remove("avatar--photo");
    }
  }
}

function saveSettings() {
  const settings = {
    brand: document.getElementById("setting-brand").value.trim(),
    engine: document.getElementById("setting-engine").value,
    price: document.getElementById("setting-price").value,
    status: document.getElementById("setting-status").value,
  };
  if (!settings.brand || Number(settings.price) < 0 || settings.price === "") {
    showToast("Enter a platform name and a valid subscription price.", "triangle-exclamation");
    return;
  }
  try {
    localStorage.setItem(settingsStorageKey, JSON.stringify(settings));
    showToast("Platform settings saved on this device.", "gear");
  } catch (error) {
    showToast("Settings could not be saved in this browser.", "triangle-exclamation");
  }
}

/* ---------- 4. TOAST NOTIFICATIONS ---------- */
let toastTimer;
function showToast(msg, icon) {
  const el = document.getElementById("toast");
  const msgEl = document.getElementById("toast-msg");
  const iconEl = document.getElementById("toast-icon");

  if (!el || !msgEl || !iconEl) return;

  msgEl.innerText = msg;
  iconEl.className = "fa-solid fa-" + (icon || "circle-check");
  el.classList.add("show");

  clearTimeout(toastTimer);
  toastTimer = setTimeout(() => el.classList.remove("show"), 3200);
}

/* ---------- 5. INITIALIZATION & LIVE FILTER ---------- */
document.addEventListener("DOMContentLoaded", () => {
  updateAdminProfileSummary();
  const profileToggle = document.getElementById("profileMenuToggle");
  const profileMenu = document.getElementById("profileMenu");
  if (profileToggle && profileMenu) {
    profileToggle.addEventListener("click", () => {
      const open = profileToggle.getAttribute("aria-expanded") === "true";
      profileToggle.setAttribute("aria-expanded", String(!open));
      profileMenu.hidden = open;
    });
    document.addEventListener("click", (event) => {
      if (!event.target.closest(".profile-menu-wrap")) {
        profileToggle.setAttribute("aria-expanded", "false");
        profileMenu.hidden = true;
      }
    });
    document.addEventListener("keydown", (event) => {
      if (event.key === "Escape") {
        profileToggle.setAttribute("aria-expanded", "false");
        profileMenu.hidden = true;
        profileToggle.focus();
      }
    });
  }

  try {
    const savedPromos = JSON.parse(localStorage.getItem(promoStorageKey) || "null");
    if (Array.isArray(savedPromos)) promos.splice(0, promos.length, ...savedPromos);
  } catch (error) {
    /* Use the sample promo list if stored data is invalid. */
  }

  renderBookings(bookings);
  renderPrompts();
  renderPromos();

  const dateEl = document.getElementById("dashboard-date");
  if (dateEl)
    dateEl.textContent = new Intl.DateTimeFormat(undefined, {
      weekday: "long",
      month: "long",
      day: "numeric",
      year: "numeric",
    }).format(new Date());

  const settings = readSettings();
  if (settings.brand) document.getElementById("setting-brand").value = settings.brand;
  if (settings.engine) document.getElementById("setting-engine").value = settings.engine;
  if (settings.price) document.getElementById("setting-price").value = settings.price;
  if (settings.status) document.getElementById("setting-status").value = settings.status;

  const initialTab = window.location.hash.slice(1);
  if (titles[initialTab]) switchAdminTab(initialTab);

  // ميزة فلترة الجدول الحية عند الكتابة بمربع البحث
  const filterInput = document.getElementById("bookings-filter");
  if (filterInput) {
    filterInput.addEventListener("input", (e) => {
      const q = e.target.value.toLowerCase().trim();
      const filtered = bookings.filter(
        (b) =>
          b.name.toLowerCase().includes(q) ||
          b.dest.toLowerCase().includes(q) ||
          b.ref.toLowerCase().includes(q) ||
          b.pay.toLowerCase().includes(q) ||
          b.status.toLowerCase().includes(q),
      );
      renderBookings(filtered);
      bookingQuery.value = q;
    });
  }

  document.getElementById("bookings-tbody")?.addEventListener("click", (event) => {
    const deleteButton = event.target.closest("[data-delete-booking]");
    if (!deleteButton) return;
    const ref = deleteButton.dataset.deleteBooking;
    if (!window.confirm(`Remove booking ${ref} from this session?`)) return;
    const index = bookings.findIndex((booking) => booking.ref === ref);
    if (index < 0) return;
    bookings.splice(index, 1);
    renderBookings(
      bookings.filter((booking) =>
        `${booking.name} ${booking.dest} ${booking.ref} ${booking.pay} ${booking.status}`
          .toLowerCase()
          .includes(bookingQuery.value),
      ),
    );
    showToast(`Booking ${ref} removed from this session.`, "trash-can");
  });
});

window.addEventListener("hashchange", () => {
  const tabId = window.location.hash.slice(1);
  if (titles[tabId]) switchAdminTab(tabId);
});

document.querySelectorAll(".logout-link, .profile-dropdown__logout").forEach((link) =>
  link.addEventListener("click", () => {
    for (const storage of [sessionStorage, localStorage]) storage.removeItem("roamlySignedInEmail");
  }),
);
