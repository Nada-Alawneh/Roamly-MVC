// Nearby hotels on an embedded Google map. Display only: no API key, booking or payment.
(() => {
    const arabic = () => document.documentElement.lang === "ar";
    const links = area => {
        const hl = arabic() ? "ar" : "en";
        return {
            embed: `https://maps.google.com/maps?q=${encodeURIComponent(`Hotels near ${area}, Jordan`)}&z=13&hl=${hl}&output=embed`,
            maps: `https://www.google.com/maps/search/?api=1&query=${encodeURIComponent(`Hotels in ${area}, Jordan`)}`,
            prices: `https://www.google.com/travel/search?q=${encodeURIComponent(`Hotels in ${area} Jordan`)}&hl=${hl}`
        };
    };
    const element = (tag, className, english, arabicText) => {
        const node = document.createElement(tag);
        if (className) node.className = className;
        if (english) {
            node.dataset.textEn = english;
            node.dataset.textAr = arabicText;
            node.textContent = arabic() ? arabicText : english;
        }
        return node;
    };

    function mount(box, open = false) {
        if (box.dataset.hotelReady) return;
        box.dataset.hotelReady = "true";
        const actions = element("div", "hotel-map__actions");
        const toggle = element("button", "btn btn--primary", "Show nearby hotels", "اعرض الفنادق القريبة");
        toggle.type = "button";
        const prices = element("a", "btn btn--soft", "Hotel prices on Google", "أسعار الفنادق على Google");
        let maps = box.querySelector("[data-hotel-search]");
        if (!maps) {
            maps = element("a", "btn btn--soft", "Open in Google Maps", "افتح في خرائط Google");
            maps.dataset.hotelSearch = "";
        }
        for (const link of [prices, maps]) {
            link.target = "_blank";
            link.rel = "noopener noreferrer";
        }
        const frame = element("iframe", "hotel-map__frame");
        frame.loading = "lazy";
        frame.referrerPolicy = "no-referrer-when-downgrade";
        frame.hidden = true;
        actions.append(toggle, prices, maps);
        box.prepend(actions, frame);

        const update = () => {
            const url = links(box.dataset.area || "Jordan");
            maps.href = url.maps;
            prices.href = url.prices;
            frame.title = arabic() ? "فنادق قريبة على خرائط Google" : "Nearby hotels on Google Maps";
            if (!frame.hidden && frame.getAttribute("src") !== url.embed) frame.src = url.embed;
        };
        const show = visible => {
            frame.hidden = !visible;
            toggle.dataset.textEn = visible ? "Hide map" : "Show nearby hotels";
            toggle.dataset.textAr = visible ? "إخفاء الخريطة" : "اعرض الفنادق القريبة";
            toggle.textContent = arabic() ? toggle.dataset.textAr : toggle.dataset.textEn;
            update();
        };
        toggle.addEventListener("click", () => show(frame.hidden));
        document.addEventListener("roamly:languagechange", update);
        box.closest("form")?.querySelector("[data-hotel-place]")?.addEventListener("change", event => {
            box.dataset.area = event.target.selectedOptions[0]?.dataset.place || box.dataset.area;
            update();
        });
        show(open);
    }

    window.RoamlyHotelMap = mount;
    document.querySelectorAll("[data-hotel-map]").forEach(box => mount(box));
})();
