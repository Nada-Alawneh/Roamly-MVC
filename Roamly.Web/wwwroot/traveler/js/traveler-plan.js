// Trip form: starting point, dates and the waiting message.
const planForm = document.querySelector("[data-traveler-plan]");
if (planForm) {
    const origin = planForm.querySelector("[data-plan-origin]");
    const local = planForm.querySelector("[data-plan-local]");
    const inbound = planForm.querySelector("[data-plan-inbound]");
    const start = planForm.elements.start;
    const end = planForm.elements.end;
    const lengthError = planForm.querySelector("[data-length-error]");
    const placeGrid = planForm.querySelector("[data-plan-places]");
    const placesError = planForm.querySelector("[data-places-error]");
    const daysError = planForm.querySelector("[data-days-error]");
    const companions = planForm.querySelector("[data-plan-with]");
    const travelers = planForm.elements.travelers;
    const generate = planForm.querySelector("[data-ai-submit]");
    const progress = planForm.querySelector("[data-ai-progress]");
    let sending = false;

    function updateArrival() {
        const fromAbroad = origin.value === "Inbound";
        for (const [group, visible] of [[local, !fromAbroad], [inbound, fromAbroad]]) {
            const field = group.querySelector("select");
            group.hidden = !visible;
            field.disabled = !visible;
            field.required = visible;
        }
    }
    function lengthIsValid() {
        const days = Math.round((Date.parse(end.value) - Date.parse(start.value)) / 86400000) + 1;
        const known = start.value && end.value;
        lengthError.hidden = !known || (days >= 1 && days <= 30);
        // Every chosen place needs a day of its own.
        daysError.hidden = !known || !lengthError.hidden || chosenPlaces() <= days;
        return lengthError.hidden && daysError.hidden;
    }
    const chosenPlaces = () => placeGrid.querySelectorAll(":checked").length;
    function placesAreValid() {
        placesError.hidden = chosenPlaces() > 0;
        return placesError.hidden;
    }
    placeGrid.addEventListener("change", () => { placesAreValid(); lengthIsValid(); });
    origin.addEventListener("change", updateArrival);
    companions.addEventListener("change", () => {
        if (companions.value === "Alone") travelers.value = 1;
        else if (companions.value === "Couple") travelers.value = 2;
        else if (companions.value && Number(travelers.value) < 2) travelers.value = 2;
    });
    start.addEventListener("change", () => {
        if (start.value) end.min = start.value;
        if (end.value && end.value < start.value) end.value = start.value;
        lengthIsValid();
    });
    end.addEventListener("change", lengthIsValid);
    planForm.addEventListener("roamly:step", event => {
        if (event.target.contains(placeGrid) && !placesAreValid()) {
            event.preventDefault();
            placeGrid.querySelector("input").focus();
        } else if (event.target.contains(end) && !lengthIsValid()) {
            event.preventDefault();
            end.focus();
        }
    });
    planForm.addEventListener("submit", event => {
        const valid = placesAreValid() && lengthIsValid();
        if (sending || !valid) {
            event.preventDefault();
            if (!sending) (placesError.hidden ? end : placeGrid.querySelector("input")).focus();
            return;
        }
        sending = true;
        generate.setAttribute("aria-disabled", "true");
        progress.hidden = false;
    });
    window.addEventListener("pageshow", () => {
        sending = false;
        generate.removeAttribute("aria-disabled");
        progress.hidden = true;
        updateArrival();
    });
}

// Day editor: each day posts one text value, rebuilt from its visible stops and note.
const daysForm = document.querySelector("[data-trip-days]");
if (daysForm) {
    // A second click must not save the same itinerary twice.
    let submitted = false;
    daysForm.addEventListener("submit", event => {
        if (submitted) event.preventDefault();
        submitted = true;
    });
    window.addEventListener("pageshow", () => { submitted = false; });
    const parts = "MDAE";
    const arabic = () => document.documentElement.lang === "ar";
    const moveNumber = daysForm.querySelector("[data-move-number]");
    const moveArea = daysForm.querySelector("[data-move-area]");
    const template = id => daysForm.querySelector(`template[data-stop-template="${CSS.escape(id)}"]`);

    daysForm.querySelectorAll("[data-day]").forEach(day => {
        const value = day.querySelector("[data-day-value]");
        const list = day.querySelector("[data-stops]");
        const picker = day.querySelector("[data-add-stop]");
        const note = day.querySelector("[data-day-note]");
        const free = day.querySelector("[data-free-day]");
        const about = day.querySelector("[data-day-about]");
        const stops = () => [...list.children];
        day.querySelector("[data-day-edit]").hidden = false;
        day.querySelector("[data-day-edit]").open = note.value !== "";

        function update() {
            const used = new Set(stops().map(stop => stop.dataset.stop));
            // Lines starting with @ are reserved for the plan itself.
            const text = note.value.split("\n").map(line => line.trim().replace(/^@+/, "")).join("\n").trim();
            value.value = [value.dataset.fixed, ...stops().map(stop => `@stop|${stop.dataset.stop}|${stop.dataset.time}`),
                about.textContent && `@about|${about.lang}|${about.textContent}`, text]
                .filter(Boolean).join("\n");
            if (free) free.hidden = used.size > 0;
            picker?.querySelectorAll("option[value]:not([value=''])").forEach(option => option.hidden = option.disabled = used.has(option.value));
        }
        // What the AI wrote no longer fits once the stops change.
        function changed() {
            about.textContent = "";
            about.hidden = true;
            day.dataset.changed = "true";
            update();
        }
        function sortStops() {
            stops().sort((a, b) => parts.indexOf(a.dataset.time) - parts.indexOf(b.dataset.time)).forEach(stop => list.append(stop));
        }
        day.addEventListener("roamly:about", update);
        list.addEventListener("change", event => {
            const select = event.target.closest("[data-stop-time]");
            if (!select) return;
            select.closest("[data-stop]").dataset.time = select.value;
            sortStops();
            select.focus();
            changed();
        });
        day.querySelector("[data-move-day]")?.addEventListener("change", event => {
            moveNumber.value = event.target.dataset.moveDay;
            moveArea.value = event.target.value;
            moveNumber.disabled = moveArea.disabled = false;
            daysForm.requestSubmit();
        });
        list.addEventListener("click", event => {
            const button = event.target.closest("[data-remove-stop]");
            if (!button) return;
            button.closest("[data-stop]").remove();
            changed();
            (list.querySelector("[data-remove-stop]") || note).focus();
        });
        picker?.addEventListener("change", () => {
            const source = picker.value && template(picker.value);
            picker.value = "";
            if (!source || stops().length >= 8) return;
            const stop = source.content.firstElementChild.cloneNode(true);
            const taken = new Set(stops().map(row => row.dataset.time));
            const time = [...source.dataset.times].find(part => !taken.has(part)) || source.dataset.times[0];
            const select = stop.querySelector("[data-stop-time]");
            stop.dataset.time = select.value = time;
            stop.querySelectorAll("[data-text-en]").forEach(field => field.textContent = arabic() ? field.dataset.textAr : field.dataset.textEn);
            [...select.options].forEach(option => option.textContent = arabic() ? option.dataset.optionAr : option.dataset.optionEn);
            list.append(stop);
            sortStops();
            changed();
        });
        note.addEventListener("input", update);
        update();
    });
    window.addEventListener("pageshow", () => moveNumber.disabled = moveArea.disabled = true);
    if (daysForm.dataset.movedDay) {
        const moved = daysForm.querySelector(`#day-${daysForm.dataset.movedDay}`);
        moved?.scrollIntoView();
    }
    if (daysForm.hasAttribute("data-write-texts")) writeTexts();
}

// The AI writes a few days at a time, and each text appears as soon as it is ready.
async function writeTexts() {
    const language = document.documentElement.lang === "ar" ? "ar" : "en";
    const progress = daysForm.querySelector("[data-texts-progress]");
    const waiting = () => [...daysForm.querySelectorAll("[data-day]")].some(day => {
        const about = day.querySelector("[data-day-about]");
        return !day.dataset.changed && day.querySelector("[data-stop]") && (!about.textContent || about.lang !== language);
    });
    const show = (field, text) => {
        field.lang = language;
        field.textContent = text;
        field.hidden = false;
    };
    try {
        while (waiting()) {
            progress.hidden = false;
            const body = new FormData();
            body.append("language", language);
            body.append("__RequestVerificationToken", daysForm.elements.__RequestVerificationToken.value);
            const response = await fetch("/jordan/plan/describe", { method: "POST", body });
            if (!response.ok) break;
            const reply = await response.json();
            for (const { number, text } of reply.days || []) {
                const day = daysForm.querySelector(`#day-${number}`);
                if (!day || day.dataset.changed) continue;
                show(day.querySelector("[data-day-about]"), text);
                day.dispatchEvent(new Event("roamly:about"));
            }
            if (!reply.more) break;
        }
    } catch {
        // The plan is complete without these texts.
    }
    progress.hidden = true;
}

// Offers: two at a time, in order of fit.
document.querySelectorAll("[data-offer-pager]").forEach(section => {
    const offers = [...section.querySelectorAll("[data-pager-list] > li")];
    const size = 2;
    if (offers.length <= size) return;
    const controls = section.querySelector("[data-pager-controls]");
    const previous = section.querySelector("[data-pager-previous]");
    const next = section.querySelector("[data-pager-next]");
    const position = section.querySelector("[data-pager-position]");
    // Coming back from an offer opens the same pair again.
    const key = `roamly-offers:${location.pathname}`;
    let first = Number(sessionStorage.getItem(key)) || 0;
    if (first >= offers.length || first % size) first = 0;

    function show() {
        offers.forEach((offer, index) => {
            offer.hidden = index < first || index >= first + size;
            if (offer.hidden) offer.querySelectorAll("video").forEach(video => video.pause());
        });
        const last = Math.min(first + size, offers.length);
        position.textContent = `${first + 1 === last ? last : `${first + 1}–${last}`} / ${offers.length}`;
        previous.disabled = first === 0;
        next.disabled = last === offers.length;
        sessionStorage.setItem(key, first);
    }
    previous.addEventListener("click", () => { first -= size; show(); });
    next.addEventListener("click", () => { first += size; show(); });
    controls.hidden = false;
    show();
});
