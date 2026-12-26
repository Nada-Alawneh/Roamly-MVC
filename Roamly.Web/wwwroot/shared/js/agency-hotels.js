// The hotels button of a package form follows the chosen destination, and the night's hotel cost is added up.
document.querySelectorAll("[data-hotel-link]").forEach(link => {
    const form = link.closest("form");
    const place = form.querySelector("[data-hotel-place]");
    const { rate, rooms } = form.elements;
    const total = form.querySelector("[data-hotel-total]");
    const follow = () => {
        const option = place.selectedOptions[0];
        const name = option?.dataset.place || option?.dataset.optionEn;
        link.hidden = !place.value || !name;
        if (!link.hidden) link.href = `https://www.google.com/maps/search/?api=1&query=${encodeURIComponent(`Hotels in ${name}, Jordan`)}`;
    };
    const sum = () => {
        if (!total) return;
        const value = Number(rate.value) * Number(rooms.value);
        total.hidden = !value;
        const amount = value.toLocaleString("en", { maximumFractionDigits: 3 });
        total.dataset.textEn = `Hotel cost this night: ${amount} JOD`;
        total.dataset.textAr = `كلفة الفندق لهالليلة: ${amount} دينار`;
        total.textContent = document.documentElement.lang === "ar" ? total.dataset.textAr : total.dataset.textEn;
    };
    place.addEventListener("change", follow);
    rate?.addEventListener("input", sum);
    rooms?.addEventListener("input", sum);
    document.addEventListener("roamly:languagechange", sum);
    follow();
    sum();
});
