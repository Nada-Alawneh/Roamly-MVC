// Payment forms marked data-checkout are reviewed in a confirmation window before they are sent.
(function () {
  const dialog = document.querySelector("[data-pay-dialog]");
  if (!dialog || !dialog.showModal) return;
  const confirm = dialog.querySelector("[data-pay-confirm]");
  const cancel = dialog.querySelector("[data-pay-cancel]");
  const wait = dialog.querySelector("[data-pay-wait]");
  let pending = null;
  const reset = () => { confirm.disabled = cancel.disabled = false; wait.hidden = true; };
  document.querySelectorAll("form[data-checkout]").forEach(form => form.addEventListener("submit", event => {
    event.preventDefault();
    pending = form;
    const item = form.dataset.itemFrom ? document.querySelector(form.dataset.itemFrom) : null;
    const name = dialog.querySelector("[data-pay-item]");
    // An offer title is already in the right language; a plan name still needs translating.
    name.toggleAttribute("data-user-content", Boolean(item));
    name.textContent = item ? item.textContent.trim() : form.dataset.item || "";
    dialog.querySelector("[data-pay-amount]").textContent = form.dataset.amount || "";
    reset();
    dialog.showModal();
  }));
  cancel.addEventListener("click", () => dialog.close());
  confirm.addEventListener("click", () => {
    if (!pending) return;
    confirm.disabled = cancel.disabled = true;
    wait.hidden = false;
    pending.submit();
  });
  window.addEventListener("pageshow", () => { reset(); if (dialog.open) dialog.close(); });
}());
