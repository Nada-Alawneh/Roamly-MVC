// The calendar and the clock in Roamly's own look. The real input stays in the form and keeps its value and its limits
// (min, max, required); this only replaces the browser's pop-up. Without the script the browser's own field still works.
(() => {
    const inputs = [...document.querySelectorAll('input[type="date"], input[type="datetime-local"], input[type="time"]')].filter(input => !input.readOnly);
    if (!inputs.length) return;
    const arabic = () => document.documentElement.lang === "ar";
    const say = (en, ar) => arabic() ? ar : en;
    const locale = () => arabic() ? "ar-JO" : "en-GB";
    const two = value => String(value).padStart(2, "0");
    const iso = date => `${date.getFullYear()}-${two(date.getMonth() + 1)}-${two(date.getDate())}`;
    const day = text => new Date(`${text}T12:00:00`);
    const number = value => value.toLocaleString(arabic() ? "ar-JO" : "en-GB", { minimumIntegerDigits: 2, useGrouping: false });
    const make = (tag, className, text) => {
        const element = document.createElement(tag);
        if (tag === "button") element.type = "button";
        if (className) element.className = className;
        if (text !== undefined) element.textContent = text;
        return element;
    };

    const sheet = make("dialog", "picker");
    sheet.dataset.userContent = "";
    document.body.append(sheet);
    let target, month, chosenDay, hour, minute;

    // The earliest and latest moment the field allows, split into day and time.
    const limit = name => {
        const text = target.getAttribute(name) || "";
        if (target.type === "time") return { day: "", time: text };
        const [date, time = ""] = text.split("T");
        return { day: date, time: time.slice(0, 5) };
    };
    const allowedDay = text => (!limit("min").day || text >= limit("min").day) && (!limit("max").day || text <= limit("max").day);
    const allowedTime = text => {
        const min = limit("min"), max = limit("max");
        const onFirst = target.type === "time" || chosenDay === min.day, onLast = target.type === "time" || chosenDay === max.day;
        return (!min.time || !onFirst || text >= min.time) && (!max.time || !onLast || text <= max.time);
    };
    const allowedHour = value => Array.from({ length: 60 }, (_, m) => `${two(value)}:${two(m)}`).some(allowedTime);

    const value = () => target.type === "date" ? chosenDay : target.type === "time" ? (hour === null ? "" : `${two(hour)}:${two(minute)}`)
        : chosenDay && hour !== null ? `${chosenDay}T${two(hour)}:${two(minute)}` : "";

    function label(input) {
        if (!input.value) return say(input.type === "time" ? "Choose a time" : "Choose a date", input.type === "time" ? "اختار الساعة" : "اختار التاريخ");
        if (input.type === "time") return new Date(`2000-01-01T${input.value}`).toLocaleTimeString(locale(), { hour: "2-digit", minute: "2-digit" });
        const [date, time] = input.value.split("T");
        const text = day(date).toLocaleDateString(locale(), { weekday: "short", day: "numeric", month: "long", year: "numeric" });
        return time ? `${text} · ${new Date(`2000-01-01T${time}`).toLocaleTimeString(locale(), { hour: "2-digit", minute: "2-digit" })}` : text;
    }

    function calendar() {
        const box = make("div", "picker__calendar");
        const bar = make("div", "picker__month");
        const previous = make("button", "picker__turn picker__turn--back"), next = make("button", "picker__turn");
        previous.setAttribute("aria-label", say("Previous month", "الشهر السابق"));
        next.setAttribute("aria-label", say("Next month", "الشهر التالي"));
        const first = new Date(month.getFullYear(), month.getMonth(), 1, 12), last = new Date(month.getFullYear(), month.getMonth() + 1, 0, 12);
        previous.disabled = !!limit("min").day && iso(new Date(first.getTime() - 86400000)) < limit("min").day;
        next.disabled = !!limit("max").day && iso(new Date(last.getTime() + 86400000)) > limit("max").day;
        previous.addEventListener("click", () => { month.setMonth(month.getMonth() - 1, 1); draw(".picker__turn--back"); });
        next.addEventListener("click", () => { month.setMonth(month.getMonth() + 1, 1); draw(".picker__turn:not(.picker__turn--back)"); });
        bar.append(previous, make("strong", "", month.toLocaleDateString(locale(), { month: "long", year: "numeric" })), next);
        const grid = make("div", "picker__days");
        // 2023-01-01 was a Sunday, the first column.
        for (let index = 0; index < 7; index++) grid.append(make("span", "", new Date(2023, 0, 1 + index).toLocaleDateString(locale(), { weekday: arabic() ? "narrow" : "short" })));
        for (let index = 0; index < first.getDay(); index++) grid.append(make("i"));
        for (let date = 1; date <= last.getDate(); date++) {
            const text = iso(new Date(month.getFullYear(), month.getMonth(), date, 12));
            const button = make("button", "picker__day", date.toLocaleString(locale()));
            button.disabled = !allowedDay(text);
            button.dataset.day = text;
            button.setAttribute("aria-pressed", String(text === chosenDay));
            button.addEventListener("click", () => {
                chosenDay = text;
                if (hour !== null && !allowedTime(`${two(hour)}:${two(minute)}`)) hour = null;
                draw(`[data-day="${text}"]`);
            });
            grid.append(button);
        }
        box.append(bar, grid);
        return box;
    }

    function clock() {
        const box = make("div", "picker__clock");
        const column = (title, values, current, allowed, choose, kind) => {
            const part = make("div"), list = make("div", "picker__times");
            for (const item of values) {
                const button = make("button", "", number(item));
                button.disabled = !allowed(item);
                button.dataset[kind] = item;
                button.setAttribute("aria-pressed", String(item === current));
                button.addEventListener("click", () => { choose(item); draw(`[data-${kind}="${item}"]`); });
                list.append(button);
            }
            part.append(make("span", "", title), list);
            return part;
        };
        const minutes = [...new Set([0, 15, 30, 45, minute])].sort((a, b) => a - b);
        box.append(
            column(say("Hour", "الساعة"), Array.from({ length: 24 }, (_, index) => index), hour, allowedHour, item => {
                hour = item;
                if (!allowedTime(`${two(hour)}:${two(minute)}`)) minute = minutes.find(m => allowedTime(`${two(hour)}:${two(m)}`)) ?? 59;
            }, "hour"),
            column(say("Minute", "الدقيقة"), minutes, hour === null ? null : minute, item => hour === null || allowedTime(`${two(hour)}:${two(item)}`), item => {
                minute = item;
                hour ??= Array.from({ length: 24 }, (_, index) => index).find(h => allowedTime(`${two(h)}:${two(item)}`)) ?? null;
            }, "minute"));
        return box;
    }

    function draw(focus) {
        const scrolled = [...sheet.querySelectorAll(".picker__times")].map(list => list.scrollTop);
        sheet.replaceChildren();
        sheet.dir = arabic() ? "rtl" : "ltr";
        const head = make("p", "picker__head", label({ type: target.type, value: value() }));
        head.setAttribute("aria-live", "polite");
        const body = make("div", "picker__body");
        if (target.type !== "time") body.append(calendar());
        if (target.type !== "date") body.append(clock());
        const actions = make("div", "picker__actions");
        const cancel = make("button", "btn btn--soft", say("Cancel", "إلغاء")), done = make("button", "btn btn--primary", say("Done", "تم"));
        cancel.addEventListener("click", () => sheet.close());
        done.disabled = !value();
        done.addEventListener("click", () => {
            target.value = value();
            sheet.close();
            target.dispatchEvent(new Event("input", { bubbles: true }));
            target.dispatchEvent(new Event("change", { bubbles: true }));
        });
        actions.append(cancel, done);
        sheet.append(head, body, actions);
        sheet.querySelectorAll(".picker__times").forEach((list, index) => {
            const pressed = list.querySelector('[aria-pressed="true"]') || list.querySelector("button:not(:disabled)");
            list.scrollTop = scrolled[index] ?? (pressed ? pressed.offsetTop - list.offsetTop - list.clientHeight / 3 : 0);
        });
        if (focus) sheet.querySelector(`${focus}:not(:disabled)`)?.focus({ preventScroll: true });
    }

    function open(input) {
        target = input;
        const [date, time] = input.type === "time" ? ["", input.value] : input.value.split("T");
        chosenDay = date || "";
        [hour, minute] = time ? time.split(":").map(Number) : [null, 0];
        const today = iso(new Date()), min = limit("min").day;
        month = day(chosenDay || (min && min > today ? min : today));
        draw();
        sheet.showModal();
    }

    sheet.addEventListener("click", event => { if (event.target === sheet) sheet.close(); });

    const refresh = [];
    for (const input of inputs) {
        const field = make("span", "picker-field");
        const button = make("button", `input picker-field__open picker-field__open--${input.type === "time" ? "time" : "date"}`);
        button.dataset.userContent = "";
        input.before(field);
        field.append(button, input);
        input.tabIndex = -1;
        button.addEventListener("click", () => open(input));
        refresh.push(() => { button.textContent = label(input); button.classList.toggle("is-empty", !input.value); });
    }
    const update = () => setTimeout(() => refresh.forEach(run => run()));
    ["change", "input", "reset"].forEach(name => document.addEventListener(name, update));
    document.addEventListener("roamly:languagechange", () => setTimeout(update));
    update();
})();
