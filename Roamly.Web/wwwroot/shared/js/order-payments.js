(() => {
  "use strict";
  const P = window.RoamlyPlatform;
  const key = "roamlyOrderPayments";
  const orders = () => P.read(key, []);
  function save(order) { P.write(key, [...orders().filter(({id}) => id !== order.id), order]); }
  function visible(id) {
    if (P.account()?.role !== "traveler") return null;
    return orders().find((order) => order.id === id && (order.owner === P.email() || order.recipients?.includes(P.email())));
  }
  function quote(order) {
    const {terms} = order;
    if (order.kind === "agency") {
      const result = window.RoamlyAgency.quote(terms.packageId, terms.party, terms.audience, terms.customId, order.owner);
      if (terms.signature !== result.signature) throw new Error("The package changed. Review it again.");
      return {title: result.offer.title, total: result.totalCents};
    }
    const result = P.directSupplierQuote(terms.serviceId, terms.travelers);
    if (!result) throw new Error("The service is unavailable.");
    return {title: result.service.title, total: result.totalCents};
  }
  function start(kind, terms) {
    if (P.account()?.role !== "traveler") throw new Error("Sign in as a traveler.");
    const order = {id: crypto.randomUUID(), kind, terms, owner: P.email(), paidBy: [],
      count: terms.party || terms.travelers, currency: kind === "agency" ? "JOD" : "USD"};
    const {title, total} = quote(order);
    if (total !== terms.totalCents) throw new Error("The price changed. Review the offer again.");
    save({...order, title});
    return order.id;
  }
  function configure(id, guests) {
    const order = visible(id);
    if (!order || order.owner !== P.email() || order.paidBy.length) throw new Error("Payment is already in progress.");
    const recipients = [order.owner, ...guests];
    if (guests.length && (recipients.length !== order.count || new Set(recipients).size !== recipients.length ||
      guests.some((guest) => !P.friends().includes(guest)) || recipients.length > order.terms.totalCents)) {
      throw new Error("Choose one different Roamly friend for each additional traveler.");
    }
    save({...order, recipients});
  }
  function share(order, index) {
    const count = order.recipients?.length || 1;
    return Math.floor(order.terms.totalCents / count) + Number(index < order.terms.totalCents % count);
  }
  function pay(id) {
    const order = visible(id);
    const index = order?.recipients?.indexOf(P.email()) ?? -1;
    if (index < 0) throw new Error("This payment is unavailable.");
    if (order.paidBy.includes(index)) return;
    if (quote(order).total !== order.terms.totalCents) throw new Error("The price changed. Reopen the offer.");
    const paidBy = [...order.paidBy, index];
    const confirmed = paidBy.length === order.recipients.length;
    if (confirmed) {
      const payment = {mode: order.recipients.length > 1 ? "split" : "full",
        shares: order.recipients.map((_, i) => share(order, i) / 100), paidShares: paidBy};
      const terms = {...order.terms, id, owner: order.owner, payment};
      if (order.kind === "agency") window.RoamlyAgency.book(terms);
      else P.bookSupplierService(terms);
    }
    save({...order, paidBy, confirmed});
  }
  function between(friend) {
    if (P.account()?.role !== "traveler") return [];
    const user = P.email();
    return orders().filter((order) => order.recipients?.length > 1 && (
      (order.owner === user && order.recipients.includes(friend)) ||
      (order.owner === friend && order.recipients.includes(user))
    ));
  }
  window.RoamlyOrderPayments = {start, visible, configure, share, pay, between};
})();
