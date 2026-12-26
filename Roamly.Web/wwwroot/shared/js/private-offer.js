// The lowest total of a private offer follows the number of travelers: suppliers' prices plus Roamly's 20%.
(() => {
    const total = document.querySelector("[data-group-cost]"), text = document.querySelector("[data-lowest-total]");
    const guests = total?.form.elements.partySize;
    if (!guests || !text) return;
    const show = () => {
        const count = Number(guests.value);
        const lowest = Math.ceil((Number(total.dataset.groupCost) + Number(total.dataset.travelerCost) * count) / .8 * 1000 - 1e-6) / 1000;
        total.min = count > 0 ? lowest : .001;
        text.textContent = count > 0 ? `${lowest} JOD` : "–";
    };
    guests.addEventListener("input", show);
    show();
})();
