(function () {
  "use strict";
  const read = (key, fallback) => {
    try {
      const value = JSON.parse(localStorage.getItem(key));
      return Array.isArray(fallback) && !Array.isArray(value) ? fallback : (value ?? fallback);
    } catch {
      return fallback;
    }
  };
  const write = (key, value) => localStorage.setItem(key, JSON.stringify(value));
  const defaultAdmin = Object.freeze({
    id: "roamly-admin-nada",
    name: "Nada Alawneh",
    email: "nada@roamly.com",
    role: "admin",
    passwordHash: "4c589d2659d2c7b334662babc1a10c99113c61eb7fbe6269acdaf16401d1be30",
  });
  function cleanPrototypeData() {
    if (read("roamly-clean-baseline-v3", false)) return;
    const accounts = read("roamlyLocalAccounts", []);
    const testEmail = (email) =>
      /^(?:walkthrough-(?:traveler|supplier|agency)-1207@example\.test|walkthrough-admin@roamly\.example|jordanhorizons@roamly\.com|nada@rami\.com)$/i.test(
        String(email || ""),
      );
    const sample = (row) =>
      Boolean(
        row?.isDemo ||
        row?.isExample ||
        row?.example ||
        row?.sample ||
        row?.testData ||
        /^(?:qa-|roamly-seed-|roam-demo-|demo-(?:agency|community)-|agency-example-|jordanhorizons-|adventure-starter:|culinary-starter:|culture-starter:|initial-roster:)/.test(
          String(row?.id || ""),
        ),
      );
    const removed = accounts.filter(
      (row) =>
        sample(row) ||
        testEmail(row.email) ||
        ((row.role === "admin" || row.email === defaultAdmin.email) &&
          !(row.id === defaultAdmin.id && row.email === defaultAdmin.email)),
    );
    const ids = new Set(removed.map((row) => row.id).filter(Boolean));
    const emails = new Set(removed.map((row) => row.email).filter(Boolean));
    const referenceIsSample = (row) =>
      sample(row) ||
      [row.agencyId, row.supplierId, row.packageId, row.serviceId].some(
        (id) => ids.has(id) || sample({ id }),
      ) ||
      [row.email, row.owner, row.travelerEmail].some((email) => emails.has(email) || testEmail(email));
    for (const key of [
      "roamly-market-services",
      "roamly-market-requests",
      "roamly-supplier-employees",
      "roamlySubscriptionReceipts",
      "roamly-agency-packages",
      "roamly-agency-messages",
      "roamly-agency-requests",
      "roamly-agency-coordination",
      "roamly-community-posts",
      "roamlyOrderPayments",
    ]) {
      const rows = read(key, []);
      const retained = rows.filter((row) => row && !referenceIsSample(row));
      if (retained.length !== rows.length) write(key, retained);
    }
    for (const row of removed) {
      localStorage.removeItem("roamly-supplier-staff:" + row.id);
    }
    for (const address of [
      ...emails,
      ...["traveler", "supplier", "agency"].map((role) => "walkthrough-" + role + "-1207@example.test"),
    ]) {
      for (const prefix of [
        "roamlyEntitlement:",
        "roamlyFreePlanUsed:",
        "roamlyItineraries:",
        "roamlyUserProfile:",
        "roamlyFriends:",
      ]) {
        localStorage.removeItem(prefix + address);
      }
    }
    const oldPromoCodes = new Set(["ROAM20", "VIP50", "WELCOME10"]);
    const promos = read("roamly-admin-promos", []);
    const retainedPromos = promos.filter(
      (row) => !oldPromoCodes.has(row.code) || !["142 users", "48 users", "312 users"].includes(row.redemp),
    );
    if (retainedPromos.length !== promos.length) write("roamly-admin-promos", retainedPromos);
    write("roamlyLocalAccounts", [
      ...accounts.filter((row) => !removed.includes(row) && row.id !== defaultAdmin.id),
      defaultAdmin,
    ]);
    for (const storage of [localStorage, sessionStorage]) {
      const signedIn = storage.getItem("roamlySignedInEmail");
      if (signedIn && emails.has(signedIn)) storage.removeItem("roamlySignedInEmail");
    }
    write("roamly-clean-baseline-v3", true);
  }
  cleanPrototypeData();
  const email = () =>
    String(
      sessionStorage.getItem("roamlySignedInEmail") || localStorage.getItem("roamlySignedInEmail") || "",
    )
      .trim()
      .toLowerCase();
  const account = () =>
    read("roamlyLocalAccounts", []).find(
      (a) =>
        !a.suspended &&
        (!a.mustChangePassword || a.agencyStatus === "needs-information") &&
        (["admin", "traveler"].includes(a.role) ||
          (a.role === "supplier" && a.supplierStatus) ||
          (a.role === "agency" && a.agencyStatus)) &&
        a.email?.toLowerCase() === email(),
    );
  const normalizeEmail = (value) =>
    String(value || "")
      .trim()
      .toLowerCase();
  const validEmail = (value) =>
    /^[^\s@<>?,;&]+@[^\s@<>?,;&]+\.[^\s@<>?,;&]+$/.test(value) && value.length <= 254;
  const membersKey = (tripId) => "roamlyTripMembers:" + email() + ":" + tripId;
  const tripMembers = (tripId) => (email() && tripId ? read(membersKey(tripId), []) : []);
  const friends = () =>
    [...new Set(read("roamlyFriends:" + email(), []).map(normalizeEmail))].filter(
      (friend) => friend !== email() && validEmail(friend),
    );
  function saveTripMembers(tripId, entries) {
    if (!account() || !tripId) return false;
    const members = [...new Set(entries.map(normalizeEmail))];
    if (members.length > 19 || members.some((member) => member === email() || !validEmail(member)))
      return false;
    write(membersKey(tripId), members);
    return true;
  }
  function splitRecipients(tripId, travelers) {
    if (!account()) return null;
    const recipients = [email(), ...tripMembers(tripId)];
    const unique = new Set(recipients.map(normalizeEmail));
    const contacts = new Set(friends());
    return unique.size === travelers &&
      recipients.length === travelers &&
      validEmail(recipients[0]) &&
      recipients.slice(1).every((member) => contacts.has(member))
      ? recipients
      : null;
  }
  function entitlement(user = email()) {
    return read("roamlyEntitlement:" + user, { credits: 0, expiresAt: null, plan: null });
  }
  function generationAccess(user = email()) {
    if (!user || account()?.role !== "traveler") return "signin";
    if (localStorage.getItem("roamlyFreePlanUsed:" + user) !== "1") return "free";
    const paid = entitlement(user);
    if (paid.expiresAt && Date.parse(paid.expiresAt) > Date.now()) return "subscription";
    if (paid.credits > 0) return "credit";
    return "upgrade";
  }
  function consumeGeneration() {
    const user = email(),
      access = generationAccess(user);
    if (access === "signin" || access === "upgrade") return false;
    if (access === "free") localStorage.setItem("roamlyFreePlanUsed:" + user, "1");
    if (access === "credit") {
      const value = entitlement(user);
      value.credits--;
      write("roamlyEntitlement:" + user, value);
    }
    return true;
  }
  function supplierPlan(name, amount, months, earningsExport = true) {
    return {
      name,
      amount,
      months,
      currency: "USD",
      role: "supplier",
      earningsExport,
    };
  }
  const plans = {
    solo: { name: "Solo Explorer", amount: 299, currency: "USD", credits: 1 },
    pro: { name: "Pro Unlimited", amount: 499, currency: "JOD", months: 1 },
    family: { name: "Family Annual", amount: 3999, currency: "USD", months: 12 },
    "supplier-starter": {
      name: "Supplier Registration",
      amount: 3300,
      currency: "USD",
      role: "supplier",
      registration: true,
    },
    "agency-registration": {
      name: "Agency Registration",
      amount: 3300,
      currency: "USD",
      role: "agency",
      registration: true,
    },
    "agency-monthly": { name: "Agency Monthly", amount: 5500, currency: "USD", role: "agency", months: 1 },
    "agency-annual": { name: "Agency Annual", amount: 55000, currency: "USD", role: "agency", months: 12 },
    supplier: supplierPlan("Supplier Monthly", 5500, 1),
    "supplier-annual": supplierPlan("Supplier Annual", 55000, 12),
  };
  const partnerRegistered = (role, user = email()) =>
    Boolean(user) &&
    read("roamlySubscriptionReceipts", []).some(
      (receipt) =>
        receipt.email === user &&
        receipt.plan === (role === "agency" ? "agency-registration" : "supplier-starter") &&
        receipt.status === "Paid (demo)",
    );
  const onboardingKey = "roamlyPasswordSetupEmail";
  const onboardingAccount = () => {
    const user = sessionStorage.getItem(onboardingKey);
    return read("roamlyLocalAccounts", []).find(
      (row) =>
        row.email === user &&
        row.mustChangePassword &&
        !row.suspended &&
        ((row.role === "supplier" && row.supplierStatus === "approved") ||
          (row.role === "agency" && row.agencyStatus === "approved")),
    );
  };
  function partnerOnboardingPaid(partner) {
    if (
      !partner ||
      !["supplier", "agency"].includes(partner.role) ||
      !partnerRegistered(partner.role, partner.email)
    )
      return false;
    const access = entitlement(partner.email);
    return plans[access.plan]?.role === partner.role && Date.parse(access.expiresAt) > Date.now();
  }
  function partnerOnboardingOptions(partner) {
    const agency = partner?.role === "agency";
    return {
      registration: agency ? "agency-registration" : "supplier-starter",
      subscriptions: agency ? ["agency-monthly", "agency-annual"] : ["supplier", "supplier-annual"],
    };
  }
  function completePartnerOnboardingPayment(planId) {
    const partner = onboardingAccount();
    if (!partner) throw new Error("Sign in with your approved partner account.");
    const options = partnerOnboardingOptions(partner);
    if (!options.subscriptions.includes(planId))
      throw new Error("Choose a subscription for your account type.");
    if (partnerOnboardingPaid(partner)) return;
    activatePlan(options.registration, "onboarding-registration-" + partner.id, partner);
    activatePlan(planId, crypto.randomUUID(), partner);
  }
  const supplierRegistered = (user = email()) => partnerRegistered("supplier", user);
  function agencyHasAccess(agency) {
    if (
      agency?.role !== "agency" ||
      agency.suspended ||
      agency.mustChangePassword ||
      agency.agencyStatus !== "approved" ||
      !partnerRegistered("agency", agency.email)
    )
      return false;
    const access = entitlement(agency.email);
    return plans[access.plan]?.role === "agency" && Date.parse(access.expiresAt) > Date.now();
  }
  function supplierCanReceiveBookings(supplier) {
    if (!supplier) return true;
    if (
      supplier.suspended ||
      supplier.mustChangePassword ||
      (supplier.supplierStatus && supplier.supplierStatus !== "approved")
    )
      return false;
    const registered = supplierRegistered(supplier.email);
    if (!registered && !supplier.requiresSupplierSubscription) return true;
    return hasActiveSupplierSubscription(supplier);
  }
  function hasActiveSupplierSubscription(supplier) {
    if (
      supplier?.role !== "supplier" ||
      supplier.suspended ||
      supplier.mustChangePassword ||
      !supplierRegistered(supplier.email)
    )
      return false;
    const access = entitlement(supplier.email);
    return plans[access.plan]?.role === "supplier" && Date.parse(access.expiresAt) > Date.now();
  }
  function isBookableSupplierOffer(service, supplier) {
    return Boolean(
      service &&
      !service.isDemo &&
      service.published !== false &&
      Number.isFinite(Number(service.price)) &&
      Number(service.price) > 0 &&
      supplierCanReceiveBookings(supplier),
    );
  }
  function isPlannerSupplierOffer(service, supplier) {
    if (supplier?.role !== "supplier") return false;
    return isBookableSupplierOffer(service, supplier);
  }
  function activatePlan(id, receiptId, onboarding) {
    const plan = plans[id];
    const buyer = onboarding ? onboardingAccount() : account();
    const user = buyer?.email;
    if (
      !plan ||
      !buyer ||
      (onboarding && onboarding.email !== user) ||
      buyer.role !== (plan.role || "traveler")
    ) {
      throw new Error("Sign in with the account type for this plan.");
    }
    if (plan.role === "supplier" && buyer.supplierStatus !== "approved")
      throw new Error("Your company must be approved first.");
    if (plan.role === "agency" && buyer.agencyStatus !== "approved")
      throw new Error("Your office must be approved first.");
    const receipts = read("roamlySubscriptionReceipts", []);
    if (receipts.some((r) => r.id === receiptId)) return;
    if (plan.registration && partnerRegistered(plan.role, user)) return;
    if (
      ["supplier", "agency"].includes(plan.role) &&
      !plan.registration &&
      !partnerRegistered(plan.role, user)
    ) {
      throw new Error("Complete supplier registration first.");
    }
    const current = entitlement(user);
    let expiresAt = current.expiresAt;
    if (plan.months) {
      const currentExpiry =
        plan.role && plans[current.plan]?.role !== plan.role ? 0 : Date.parse(current.expiresAt) || 0;
      const base = new Date(Math.max(Date.now(), currentExpiry));
      const originalDay = base.getUTCDate();
      base.setUTCDate(1);
      base.setUTCMonth(base.getUTCMonth() + plan.months);
      const lastDay = new Date(Date.UTC(base.getUTCFullYear(), base.getUTCMonth() + 1, 0)).getUTCDate();
      base.setUTCDate(Math.min(originalDay, lastDay));
      expiresAt = base.toISOString();
    }
    if (!plan.registration)
      write("roamlyEntitlement:" + user, {
        credits: (current.credits || 0) + (plan.credits || 0),
        expiresAt,
        plan: id,
        role: plan.role || "traveler",
        updatedAt: new Date().toISOString(),
      });
    receipts.push({
      id: receiptId,
      email: user,
      plan: id,
      role: plan.role || "traveler",
      ...(plan.registration && { kind: "registration" }),
      amountCents: plan.amount,
      currency: plan.currency,
      status: "Paid (demo)",
      createdAt: new Date().toISOString(),
    });
    write("roamlySubscriptionReceipts", receipts);
  }
  function offerRate(code) {
    if (!code || code === "USD") return 1;
    const rate = Number(read("roamlyCurrencyRatesUSD", {}).rates?.[code]);
    return Number.isFinite(rate) && rate > 0 ? rate : 0;
  }

  function displayCurrency() {
    const selected = localStorage.getItem("roamlyCurrency") || "USD";
    const rate = /^[A-Z]{3}$/.test(selected) ? offerRate(selected) : 0;
    const code = rate ? selected : "USD";
    const digits = new Intl.NumberFormat(undefined, { style: "currency", currency: code }).resolvedOptions()
      .maximumFractionDigits;
    return { code, rate: rate || 1, digits };
  }

  function convertOfferPrice(amount, source = "USD", target = "USD") {
    if (source === target) return Number(amount);
    const sourceRate = offerRate(source);
    const targetRate = offerRate(target);
    return sourceRate && targetRate ? (Number(amount) / sourceRate) * targetRate : Number(amount);
  }

  function formatOfferPrice(amount, source = "USD") {
    const currency = displayCurrency();
    const code = offerRate(source) ? currency.code : source;
    return new Intl.NumberFormat(undefined, { style: "currency", currency: code }).format(
      convertOfferPrice(amount, source, code),
    );
  }

  function supplierAmounts(grossCents, commissionRate = 0.1) {
    const commissionCents = Math.round(grossCents * commissionRate);
    return {
      grossCents,
      commissionCents,
      netCents: grossCents - commissionCents,
      commissionRate,
      currency: "USD",
    };
  }
  function finances(booking) {
    if (booking.financials) return booking.financials;
    const service =
      booking.serviceSnapshot ||
      read("roamly-market-services", []).find((s) => s.id === booking.serviceId) ||
      {};
    const quantity =
      service.category === "transport" && service.priceUnit !== "person"
        ? 1
        : Math.max(1, Number(booking.travelers) || 1);
    const grossCents = Math.round(
      (Number(booking.agreedPrice) ||
        Number(booking.payment?.estimatedTotal) ||
        Number(service.price) * quantity ||
        0) * 100,
    );
    const supplier = read("roamlyLocalAccounts", []).find((item) => item.id === booking.supplierId);
    return supplierAmounts(grossCents, supplier?.supplierStatus ? 0.2 : 0.1);
  }
  function ledger(owner) {
    return read("roamly-market-requests", [])
      .filter(
        (b) =>
          !b.tripOnly &&
          (!owner || b.supplierId === owner) &&
          b.status !== "Inquiry" &&
          !["Cancelled", "Rejected", "Refunded"].includes(b.status),
      )
      .map((b) => ({
        ...b,
        financials: finances(b),
        settled: ["Confirmed", "Completed"].includes(b.status) && b.payment?.status === "Paid (demo)",
      }));
  }
  function directSupplierQuote(serviceId, travelers) {
    const service = read("roamly-market-services", []).find((item) => item.id === serviceId);
    const supplier = read("roamlyLocalAccounts", []).find((item) => item.id === service?.supplierId);
    const capacity = parseInt(service?.capacity, 10);
    if (
      !supplier ||
      !isBookableSupplierOffer(service, supplier) ||
      !Number.isInteger(travelers) ||
      travelers < 1 ||
      travelers > (capacity > 0 ? capacity : 100)
    )
      return null;
    const quantity = service.category === "transport" && service.priceUnit !== "person" ? 1 : travelers;
    const rate = offerRate(service.currency || "USD");
    if (!rate) return null;
    const totalCents = Math.round((Number(service.price) / rate) * quantity * 100);
    if (!Number.isSafeInteger(totalCents) || totalCents <= 0) return null;
    return {
      service,
      supplier,
      totalCents,
      unit:
        quantity === 1 && service.category === "transport" && service.priceUnit !== "person"
          ? "vehicle"
          : "person",
    };
  }

  function bookSupplierService({ id, serviceId, travelers, date, totalCents, owner, payment }) {
    const traveler = owner
      ? read("roamlyLocalAccounts", []).find((entry) => entry.email === owner && !entry.suspended)
      : account();
    if (owner && !window.RoamlyOrderPayments?.visible(id)) throw new Error("This payment is unavailable.");
    if (traveler?.role !== "traveler" || !id || !/^\d{4}-\d{2}-\d{2}$/.test(date)) {
      throw new Error("Sign in as a traveler and choose a booking date.");
    }
    const today = new Date();
    const startOfDay = new Date(today.getFullYear(), today.getMonth(), today.getDate());
    const selectedDate = new Date(date + "T00:00:00");
    const validDate =
      Number.isFinite(selectedDate.getTime()) &&
      [selectedDate.getFullYear(), selectedDate.getMonth() + 1, selectedDate.getDate()]
        .map((part, index) => String(part).padStart(index ? 2 : 4, "0"))
        .join("-") === date;
    if (!validDate || selectedDate < startOfDay) throw new Error("Choose today or a future date.");
    const requests = read("roamly-market-requests", []);
    const existing = requests.find(
      (booking) => booking.id === id && booking.travelerEmail === traveler.email,
    );
    if (existing) return existing;
    const quote = directSupplierQuote(serviceId, travelers);
    if (!quote || quote.totalCents !== totalCents)
      throw new Error("The price or availability changed. Open the service again to review it.");
    const { service, supplier } = quote;
    const amount = totalCents / 100;
    const now = new Date().toISOString();
    const booking = {
      id,
      serviceId,
      supplierId: supplier.id,
      supplierName: service.supplierName || supplier.businessName || supplier.name,
      serviceTitle: service.title,
      serviceType: service.serviceType,
      category: service.category,
      travelerEmail: traveler.email,
      travelerName: traveler.name,
      travelers,
      date,
      serviceSnapshot: {
        title: service.title,
        category: service.category,
        description: service.description,
        price: service.price,
        priceUnit: service.priceUnit,
        location: service.location || service.serviceArea,
        currency: service.currency || "USD",
      },
      status: "Confirmed",
      createdAt: now,
      travelerConfirmedAt: now,
      agreedPrice: amount,
      messages: [],
      payment: {
        mode: "full",
        status: "Paid (demo)",
        estimatedTotal: amount,
        currency: "USD",
        shares: [amount],
        paidShares: [0],
        receiptId: "demo-" + id,
        ...payment,
      },
    };
    booking.financials = finances(booking);
    write("roamly-market-requests", [...requests, booking]);
    return booking;
  }

  function paySupplierBooking(id) {
    const all = read("roamly-market-requests", []),
      owner = email() || sessionStorage.getItem("roamlyMarketplaceGuestEmail") || "";
    const booking = all.find(
      (r) => r.id === id && r.travelerEmail === owner && r.travelerConfirmedAt && r.status === "Confirmed",
    );
    if (!booking || booking.packagePayment) return false;
    if (booking.payment?.status === "Paid (demo)") return true;
    if (booking.payment?.mode === "split") return false;
    const amount = Number(booking.agreedPrice);
    if (!Number.isFinite(amount) || amount <= 0) return false;
    booking.payment = {
      mode: "full",
      status: "Paid (demo)",
      estimatedTotal: amount,
      currency: "USD",
      shares: [amount],
      paidShares: [0],
      receiptId: "demo-" + id,
    };
    booking.financials = finances({ ...booking, financials: null });
    write("roamly-market-requests", all);
    return true;
  }
  window.RoamlyPlatform = {
    adminIdentity: { name: defaultAdmin.name, email: defaultAdmin.email },
    read,
    write,
    email,
    account,
    normalizeEmail,
    validEmail,
    tripMembers,
    friends,
    saveTripMembers,
    splitRecipients,
    entitlement,
    generationAccess,
    consumeGeneration,
    plans,
    supplierRegistered,
    partnerRegistered,
    agencyHasAccess,
    supplierCanReceiveBookings,
    hasActiveSupplierSubscription,
    isBookableSupplierOffer,
    isPlannerSupplierOffer,
    activatePlan: (id, receiptId) => activatePlan(id, receiptId),
    onboardingAccount,
    partnerOnboardingPaid,
    partnerOnboardingOptions,
    completePartnerOnboardingPayment,
    finances,
    supplierAmounts,
    displayCurrency,
    convertOfferPrice,
    formatOfferPrice,
    ledger,
    paySupplierBooking,
    directSupplierQuote,
    bookSupplierService,
  };
})();
