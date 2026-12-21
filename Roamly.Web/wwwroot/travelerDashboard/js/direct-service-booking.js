(() => {
  "use strict";
  const platform = window.RoamlyPlatform;
  const dialog = document.getElementById("direct-service-dialog");
  if (!dialog) return;
  const form = dialog.querySelector("form");
  const fields = form.querySelector("[data-direct-fields]");
  const feedback = form.querySelector("[data-direct-feedback]");
  const pay = form.querySelector("[data-direct-pay]");
  let current = null;
  const planner = new URLSearchParams(location.search);

  const quote = () => current && platform.directSupplierQuote(current.serviceId, Number(form.elements.travelers.value));
  function refreshTotal() {
    const next = quote();
    pay.disabled = !next;
    form.querySelector("[data-direct-total]").textContent = next ? platform.formatOfferPrice(next.totalCents / 100) : "Unavailable";
    if (current) current.totalCents = next?.totalCents;
  }

  document.addEventListener("click", (event) => {
    const trigger = event.target.closest("[data-direct-book]");
    if (!trigger) return;
    if (platform.account()?.role !== "traveler") {
      const resume = new URLSearchParams(location.search);
      resume.set("book", trigger.dataset.directBook);
      const next = "adventure-marketplace.html?" + resume;
      location.href = "sign-in.html?next=" + encodeURIComponent(next);
      return;
    }
    const serviceId = trigger.dataset.directBook;
    const initial = platform.directSupplierQuote(serviceId, 1);
    if (!initial) return;
    const details = document.getElementById("market-details-dialog");
    if (details?.open) details.close();
    current = { id: "direct-" + crypto.randomUUID(), serviceId };
    form.reset();
    form.elements.travelers.max = parseInt(initial.service.capacity, 10) || 100;
    const today = new Date();
    form.elements.date.min = new Date(today.getTime() - today.getTimezoneOffset() * 60000).toISOString().slice(0, 10);
    form.elements.date.value = form.elements.date.min;
    const requestedDate = planner.get("travelDate");
    if (requestedDate && requestedDate >= form.elements.date.min) {
      form.elements.date.value = requestedDate;
      if (!form.elements.date.value) form.elements.date.value = form.elements.date.min;
    }
    const requestedTravelers = Number(planner.get("travelers"));
    if (Number.isInteger(requestedTravelers) && requestedTravelers > 0) {
      form.elements.travelers.value = requestedTravelers;
    }
    form.querySelector("h2").textContent = initial.service.title;
    form.querySelector("[data-direct-location]").textContent = initial.service.location || initial.service.serviceArea || "";
    fields.hidden = false;
    pay.hidden = false;
    feedback.textContent = form.elements.travelers.validity.rangeOverflow
      ? "The selected group exceeds this service’s capacity. Choose a smaller group to continue."
      : "";
    refreshTotal();
    dialog.showModal();
  });

  form.elements.travelers.addEventListener("input", () => {
    feedback.textContent = "";
    refreshTotal();
  });
  form.querySelectorAll("[data-direct-close]").forEach((button) => button.addEventListener("click", () => dialog.close()));
  form.addEventListener("submit", (event) => {
    event.preventDefault();
    if (!current || pay.hidden || pay.disabled) return;
    try {
      const id = window.RoamlyOrderPayments.start("supplier", {
        ...current, travelers: Number(form.elements.travelers.value), date: form.elements.date.value
      });
      location.href = "payment.html?order=" + encodeURIComponent(id);
    } catch (error) {
      feedback.textContent = error.message;
      refreshTotal();
    }
  });
  const requested = new URLSearchParams(location.search).get("book");
  if (requested && platform.account()?.role === "traveler") {
    document.addEventListener("DOMContentLoaded", () => {
      const params = new URL(location.href);
      params.searchParams.delete("book");
      history.replaceState(null, "", params);
      [...document.querySelectorAll("[data-direct-book]")].find((button) => button.dataset.directBook === requested)?.click();
    }, {once:true});
  }
})();
