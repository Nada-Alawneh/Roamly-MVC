(function () {
  "use strict";
  const platform = window.RoamlyPlatform;
  const interests = Object.freeze({
    adventure: "Adventure & Nature",
    culinary: "Culinary & Food",
    culture: "Culture & History",
  });
  function packageInterests(row) {
    const values = Array.isArray(row.interests) ? row.interests : [row.interest];
    return Object.entries(interests)
      .filter(([id, label]) => values.includes(id) || values.includes(label))
      .map(([id]) => id);
  }
  const read = (key) => platform.read("roamly-agency-" + key, []);
  const write = (key, rows) => platform.write("roamly-agency-" + key, rows);
  const mine = (key, agency) => read(key).filter((row) => row.agencyId === agency.id);
  const catalog = () => {
    const offices = new Map(platform.read("roamlyLocalAccounts", []).map((agency) => [agency.id, agency]));
    return read("packages").filter(
      (row) =>
        row.published && row.startDate >= today() && platform.agencyHasAccess(offices.get(row.agencyId)),
    );
  };
  const today = () =>
    new Intl.DateTimeFormat("en-CA", {
      timeZone: "Asia/Amman",
      year: "numeric",
      month: "2-digit",
      day: "2-digit",
    }).format(new Date());
  const money = (amount) =>
    new Intl.NumberFormat("en-JO", { style: "currency", currency: "JOD" }).format(amount / 100);
  const escape = (value) =>
    String(value ?? "").replace(
      /[&<>"']/g,
      (ch) => ({ "&": "&amp;", "<": "&lt;", ">": "&gt;", '"': "&quot;", "'": "&#39;" })[ch],
    );
  function save(key, row) {
    write(key, [...read(key).filter((entry) => entry.id !== row.id), row]);
  }
  const roomTypes = Object.freeze({
    single: "Single",
    double: "Double",
    twin: "Twin",
    family: "Family",
    shared: "Shared",
    other: "As described",
  });
  const mealPlans = Object.freeze({
    room: "Room only",
    breakfast: "Breakfast",
    half: "Breakfast and dinner",
    full: "All meals",
  });
  function accommodation(data) {
    const mode = data.get("stayMode");
    if (mode === "none") return { mode };
    const name = String(data.get("stayName") || "")
      .trim()
      .slice(0, 120);
    const nights = Number(data.get("stayNights"));
    const room = data.get("stayRoom"),
      meals = data.get("stayMeals");
    if (
      mode !== "included" ||
      !name ||
      !Number.isInteger(nights) ||
      nights < 1 ||
      nights > 60 ||
      !Object.hasOwn(roomTypes, room) ||
      !Object.hasOwn(mealPlans, meals)
    ) {
      throw new Error("Enter the hotel or camp, number of nights, room type and meals.");
    }
    return { mode, name, nights, room, meals };
  }
  function accommodationText(stay) {
    if (!stay) return "See package inclusions for accommodation details.";
    return stay.mode === "none"
      ? "No accommodation included"
      : [
          stay.name,
          stay.nights + (stay.nights === 1 ? " night" : " nights"),
          roomTypes[stay.room],
          mealPlans[stay.meals],
        ].join(" · ");
  }
  function packageTerms(offer) {
    return Object.fromEntries(
      [
        "startDate",
        "endDate",
        "pickup",
        "dropoff",
        "itinerary",
        "included",
        "exclusions",
        "cancellation",
        "accommodation",
      ].map((key) => [key, offer[key] ?? null]),
    );
  }
  function draftCustomOffer(threadId, data) {
    const office = platform.account();
    const thread = conversations().find(({ id }) => id === threadId);
    const offer = catalog().find(({ id }) => id === thread?.packageId);
    if (
      !offer ||
      office?.role !== "agency" ||
      offer.agencyId !== office.id ||
      thread.agencyId !== office.id
    )
      throw new Error("Publish this departure before sending a custom offer.");
    const party = Number(data.get("customParty")),
      audience = data.get("customAudience");
    const totalCents = Math.round(Number(data.get("customTotal")) * 100);
    const terms = Object.fromEntries(
      ["changes", "itinerary", "included", "exclusions"].map((key) => [
        key,
        String(data.get("custom-" + key) || "")
          .trim()
          .slice(0, 3000),
      ]),
    );
    if (
      !Number.isInteger(party) ||
      party < 1 ||
      party > offer.capacity ||
      !Number.isSafeInteger(totalCents) ||
      totalCents < 1 ||
      !["local", "inbound"].includes(audience) ||
      (offer.audience !== "both" && offer.audience !== audience) ||
      !terms.changes ||
      !terms.itinerary ||
      !terms.included
    )
      throw new Error("Check the group size, final price and revised details.");
    const stay = accommodation(data);
    const tripNights = Math.round((Date.parse(offer.endDate) - Date.parse(offer.startDate)) / 86400000);
    if (stay.mode === "included" && !(stay.nights <= tripNights))
      throw new Error("Accommodation nights must fit within the departure dates.");
    const now = new Date().toISOString();
    const custom = {
      id: crypto.randomUUID(),
      party,
      audience,
      totalCents,
      changes: terms.changes,
      details: {
        ...packageTerms(offer),
        itinerary: terms.itinerary,
        included: terms.included,
        exclusions: terms.exclusions,
        accommodation: stay,
      },
    };
    save("messages", {
      ...thread,
      custom,
      updatedAt: now,
      messages: [
        ...thread.messages,
        {
          by: "Agency",
          text: "I sent a custom offer. Review the changes and final price before booking.",
          at: now,
        },
      ],
    });
  }
  function quote(packageId, party, audience, customId, owner) {
    const traveler = travelerFor(owner);
    const offer = catalog().find(({ id }) => id === packageId);
    if (
      traveler?.role !== "traveler" ||
      !offer ||
      !Number.isInteger(party) ||
      party < 1 ||
      !["local", "inbound"].includes(audience) ||
      (offer.audience !== "both" && offer.audience !== audience)
    ) {
      throw new Error("This package is unavailable for booking.");
    }
    const bookings = read("requests").filter(
      (row) => row.packageId === packageId && row.status === "Paid" && !row.isExample,
    );
    if (bookings.some((row) => row.travelerEmail === traveler.email))
      throw new Error("You already booked this departure.");
    if (bookings.reduce((total, row) => total + row.party, 0) + party > offer.capacity) {
      throw new Error("There are not enough seats for this group.");
    }
    let details = packageTerms(offer);
    let totalCents = offer.priceCents * party;
    if (customId) {
      const thread = conversations().find(
        (row) =>
          row.custom?.id === customId &&
          row.travelerEmail === traveler.email &&
          row.agencyId === offer.agencyId &&
          row.packageId === offer.id,
      );
      const custom = thread?.custom;
      if (
        !custom ||
        custom.party !== party ||
        custom.audience !== audience ||
        custom.details.startDate !== offer.startDate ||
        custom.details.endDate !== offer.endDate
      )
        throw new Error("This custom offer is no longer available.");
      details = custom.details;
      totalCents = custom.totalCents;
    }
    return { offer, totalCents, details, signature: JSON.stringify(details) };
  }
  const travelerFor = (owner) =>
    owner
      ? platform.read("roamlyLocalAccounts", []).find((entry) => entry.email === owner && !entry.suspended)
      : platform.account();
  function book(terms) {
    const { id, owner, payment } = terms;
    if (owner && !window.RoamlyOrderPayments?.visible(id)) throw new Error("This payment is unavailable.");
    if (
      id &&
      read("requests").some((row) => row.id === id && row.travelerEmail === (owner || platform.email()))
    )
      return;
    const { packageId, party, audience, totalCents: expectedTotal, customId, signature } = terms;
    const accepted = quote(packageId, party, audience, customId, owner);
    const { offer, totalCents, details } = accepted;
    if (totalCents !== expectedTotal || signature !== accepted.signature)
      throw new Error("The package changed. Review the new details before confirming.");
    const traveler = travelerFor(owner);
    const commissionCents = Math.round(totalCents * 0.2);
    const now = new Date().toISOString();
    save("requests", {
      id: id || crypto.randomUUID(),
      agencyId: offer.agencyId,
      packageId,
      title: offer.title,
      startDate: offer.startDate,
      endDate: offer.endDate,
      traveler: traveler.name,
      travelerEmail: traveler.email,
      party,
      audience,
      totalCents,
      status: "Paid",
      messages: [],
      details,
      customId: customId || null,
      createdAt: now,
      paidAt: now,
      commissionCents,
      netCents: totalCents - commissionCents,
      payment,
    });
  }
  function conversations() {
    const rows = read("messages");
    const savedIds = new Set(rows.map(({ id }) => id));
    const previous = read("requests").filter(
      (row) =>
        row.messages?.length &&
        !savedIds.has(row.id) &&
        (!row.isExample || !rows.some((thread) => thread.isExample)),
    );
    return [...rows, ...previous].sort((a, b) =>
      String(b.updatedAt || b.createdAt).localeCompare(String(a.updatedAt || a.createdAt)),
    );
  }
  function message(packageId, text) {
    const traveler = platform.account();
    const offer = catalog().find(({ id }) => id === packageId);
    if (traveler?.role !== "traveler" || !offer) throw new Error("This package is unavailable.");
    const existing = conversations().find(
      (row) => row.packageId === packageId && row.travelerEmail === traveler.email,
    );
    const thread = existing || {
      id: crypto.randomUUID(),
      agencyId: offer.agencyId,
      packageId,
      title: offer.title,
      traveler: traveler.name,
      travelerEmail: traveler.email,
      messages: [],
      createdAt: new Date().toISOString(),
    };
    appendMessage(thread, "Traveler", text);
  }
  function appendMessage(thread, by, text) {
    const body = String(text || "").trim();
    if (!body || body.length > 500) throw new Error("Enter a message up to 500 characters.");
    const updatedAt = new Date().toISOString();
    save("messages", {
      ...thread,
      updatedAt,
      messages: [...thread.messages, { by, text: body, at: updatedAt }],
    });
  }
  function reply(id, text) {
    const account = platform.account();
    const thread = conversations().find((row) => row.id === id);
    if (!thread || !account) throw new Error("This conversation is unavailable.");
    if (
      account.role === "agency" &&
      account.id === thread.agencyId &&
      account.agencyStatus === "approved"
    ) {
      appendMessage(thread, "Agency", text);
    } else if (account.role === "traveler" && account.email === thread.travelerEmail) {
      appendMessage(thread, "Traveler", text);
    } else throw new Error("This conversation is unavailable.");
  }
  window.RoamlyAgency = {
    interests,
    packageInterests,
    read,
    write,
    mine,
    catalog,
    money,
    today,
    escape,
    save,
    quote,
    book,
    conversations,
    message,
    reply,
    roomTypes,
    mealPlans,
    accommodation,
    accommodationText,
    draftCustomOffer,
  };
})();
