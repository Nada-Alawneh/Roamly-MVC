// Tells the traveler how many seats the chosen day has before they press anything. The server checks again.
(() => {
    const form = document.querySelector("[data-day-seats]:not([data-day-seats=''])");
    if (!form) return;
    const taken = JSON.parse(form.dataset.daySeats);
    const capacity = Number(form.dataset.capacity);
    const date = form.querySelector("[name=date]");
    const party = form.querySelector("[name=party]");
    const submit = form.querySelector("[data-reserve-submit]");
    const status = form.querySelector("[data-seats-status]");
    const jump = form.querySelector("[data-next-day]");
    const left = day => capacity - (taken[day] || 0);
    function write(element, en, ar) {
        element.dataset.textEn = en;
        element.dataset.textAr = ar;
        element.textContent = document.documentElement.lang === "ar" ? ar : en;
    }
    function nextDay(from, seats) {
        const day = new Date(`${from}T00:00:00Z`);
        for (let step = 0; step < 366; step++) {
            day.setUTCDate(day.getUTCDate() + 1);
            const value = day.toISOString().slice(0, 10);
            if (left(value) >= seats) return value;
        }
        return null;
    }
    function show() {
        if (!date.value) return;
        const seats = Math.max(0, left(date.value));
        const wanted = Math.max(1, Number(party.value) || 1);
        const fits = seats >= wanted;
        status.classList.toggle("is-full", !fits);
        if (seats === 0) write(status, "This day is sold out.", "مقاعد هاليوم خلصت.");
        else if (!fits) write(status, `Only ${seats} seats left on this day.`, `ضل بهاليوم ${seats} بس.`);
        else write(status, `Seats left on this day: ${seats}`, `المقاعد المتاحة بهاليوم: ${seats}`);
        const other = fits || wanted > capacity ? null : nextDay(date.value, wanted);
        jump.hidden = !other;
        if (other) {
            jump.dataset.day = other;
            write(jump, `Next available day: ${other}`, `أقرب يوم متاح: ${other}`);
        }
        submit.disabled = !fits;
    }
    jump.addEventListener("click", () => { date.value = jump.dataset.day; show(); });
    date.addEventListener("input", show);
    party.addEventListener("input", show);
    show();
})();
