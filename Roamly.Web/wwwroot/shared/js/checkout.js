// Paying looks the same everywhere: the card, one button, a short wait, then the result page.
(function () {
  const waiting = document.querySelector("[data-pay-wait]");
  if (!waiting || !waiting.showModal) return;
  const dialog = document.querySelector("[data-pay-dialog]");
  let pending = null, sending = false;
  function send(form) {
    if (sending) return;
    sending = true;
    if (dialog?.open) dialog.close();
    waiting.showModal();
    setTimeout(() => form.submit(), 1500);
  }
  waiting.addEventListener("cancel", event => event.preventDefault());
  document.querySelectorAll("form[data-pay-now]").forEach(form => form.addEventListener("submit", event => {
    event.preventDefault();
    send(form);
  }));
  // Plans: the card opens over the page for the plan that was chosen.
  if (dialog) {
    document.querySelectorAll("form[data-checkout]").forEach(form => form.addEventListener("submit", event => {
      event.preventDefault();
      pending = form;
      const name = dialog.querySelector("[data-pay-item]");
      name.removeAttribute("data-user-content");
      name.textContent = form.dataset.item || "";
      dialog.querySelector("[data-pay-amount]").textContent = form.dataset.amount || "";
      dialog.showModal();
    }));
    dialog.querySelector("[data-pay-cancel]").addEventListener("click", () => dialog.close());
    dialog.querySelector("[data-pay-confirm]").addEventListener("click", () => { if (pending) send(pending); });
  }
  window.addEventListener("pageshow", () => { sending = false; if (waiting.open) waiting.close(); if (dialog?.open) dialog.close(); });
}());
