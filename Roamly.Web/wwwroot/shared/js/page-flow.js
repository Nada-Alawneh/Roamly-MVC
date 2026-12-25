// Keeps long pages short: one section, one form step or one page of a list at a time.
// Without this script every section, step and record stays visible. Loads before i18n.js, which translates the text added here.
(() => {
    const target = () => {
        try { return location.hash.length > 1 ? document.getElementById(decodeURIComponent(location.hash.slice(1))) : null; }
        catch { return null; }
    };
    const button = (text, className = "btn btn--soft") => {
        const element = document.createElement("button");
        element.type = "button";
        element.className = className;
        element.textContent = text;
        return element;
    };
    const reveals = [];

    // Sections behind a row of links. The address keeps the open section, and any link to something inside a section opens it.
    document.querySelectorAll("[data-tabs]").forEach(nav => {
        const links = [...nav.querySelectorAll('a[href^="#"]')];
        const panels = links.map(link => document.getElementById(link.hash.slice(1)));
        if (links.length < 2 || panels.includes(null)) return;
        const memory = `roamly-section:${location.pathname}`;
        const steps = nav.hasAttribute("data-tabs-steps");
        let previous, next;
        if (steps) {
            const controls = document.createElement("div");
            controls.className = "tab-steps";
            previous = button("Previous");
            next = button("Next");
            controls.append(previous, next);
            const last = panels.at(-1);
            (last.localName === "li" ? last.parentElement : last).after(controls);
            previous.addEventListener("click", () => open(current - 1, true));
            next.addEventListener("click", () => open(current + 1, true));
        }
        let current = 0;

        function show(index) {
            current = index;
            panels.forEach((panel, place) => panel.classList.toggle("is-closed-section", place !== index));
            links.forEach((link, place) => {
                if (place === index) link.setAttribute("aria-current", "true");
                else link.removeAttribute("aria-current");
            });
            const link = links[index];
            if (nav.scrollWidth > nav.clientWidth) {
                const [box, frame] = [link.getBoundingClientRect(), nav.getBoundingClientRect()];
                if (box.left < frame.left || box.right > frame.right) nav.scrollLeft += box.left - frame.left - (frame.width - box.width) / 2;
            }
            if (!steps) return;
            previous.style.visibility = index ? "" : "hidden";
            next.style.visibility = index < panels.length - 1 ? "" : "hidden";
        }
        function open(index, toTop = false) {
            show(index);
            history.replaceState(history.state, "", links[index].hash);
            if (toTop && nav.getBoundingClientRect().top < 0) nav.scrollIntoView();
        }
        nav.addEventListener("click", event => {
            const index = links.indexOf(event.target.closest("a"));
            if (index < 0 || event.ctrlKey || event.metaKey || event.shiftKey) return;
            event.preventDefault();
            open(index);
        });
        // Saving inside a section comes back to the same section.
        panels.forEach(panel => panel.addEventListener("submit", () => {
            try { sessionStorage.setItem(memory, panel.id); } catch { /* Optional. */ }
        }));
        reveals.push(element => {
            const index = panels.findIndex(panel => panel.contains(element));
            if (index >= 0) show(index);
            return index >= 0;
        });
        let start = nav.dataset.tabsStart;
        try {
            // Only right after saving: when the form led to another page, this page opens on its usual section.
            if (document.referrer && new URL(document.referrer).pathname === location.pathname) start = sessionStorage.getItem(memory) || start;
            sessionStorage.removeItem(memory);
        } catch { /* Optional. */ }
        nav.classList.add("is-ready");
        show(Math.max(0, panels.findIndex(panel => panel.id === start)));
    });

    // Lists longer than one page. The search box narrows the list first, then the pages follow what is left.
    document.querySelectorAll("[data-list-pager]").forEach((list, order) => {
        const size = Number(list.dataset.listPager) || 5;
        const items = [...list.children];
        if (items.length <= size) return;
        const key = list.id || `list-${order}`;
        const controls = document.createElement("nav");
        controls.className = "list-pager";
        controls.setAttribute("aria-label", "List pages");
        const previous = button("Previous"), next = button("Next"), position = document.createElement("span");
        position.dir = "ltr";
        position.dataset.userContent = "";
        position.setAttribute("role", "status");
        controls.append(previous, position, next);
        list.after(controls);
        // Going back to this page opens the list where it was left.
        let page = Number(history.state?.lists?.[key]) || 0;

        function show() {
            const found = items.filter(item => !item.hidden);
            const pages = Math.max(1, Math.ceil(found.length / size));
            page = Math.min(Math.max(page, 0), pages - 1);
            items.forEach(item => item.classList.toggle("is-other-page", !item.hidden && Math.floor(found.indexOf(item) / size) !== page));
            list.querySelectorAll(".is-other-page video").forEach(video => video.pause());
            const [first, last] = [page * size + 1, Math.min((page + 1) * size, found.length)];
            position.textContent = `${first === last ? last : `${first}–${last}`} / ${found.length}`;
            previous.disabled = page === 0;
            next.disabled = page === pages - 1;
            controls.hidden = pages === 1;
        }
        function move(step) {
            page += step;
            show();
            history.replaceState({ ...history.state, lists: { ...history.state?.lists, [key]: page } }, "");
            if (list.getBoundingClientRect().top < 0) list.scrollIntoView();
        }
        previous.addEventListener("click", () => move(-1));
        next.addEventListener("click", () => move(1));
        list.addEventListener("roamly:filtered", event => { if (event.detail) page = 0; show(); });
        reveals.push(element => {
            const index = items.findIndex(item => item.contains(element));
            if (index < 0) return false;
            page = Math.floor(index / size);
            show();
            return true;
        });
        show();
    });

    // Long forms, one part at a time. "edit" forms keep the save button in sight and let every part open directly.
    document.querySelectorAll("form[data-step-form]").forEach(form => {
        const parts = [...form.querySelectorAll(":scope > fieldset")];
        const footer = form.querySelector(":scope > [data-step-submit]");
        if (parts.length < 2 || !footer) return;
        const editing = form.dataset.stepForm === "edit";
        const submit = footer.querySelector("[type=submit]");
        const bar = document.createElement("ol");
        bar.className = editing ? "step-bar step-bar--edit" : "step-bar";
        const tabs = parts.map((part, index) => {
            const item = document.createElement("li"), tab = button("", "step-bar__step");
            if (!editing) {
                const mark = document.createElement("span");
                mark.className = "step-bar__mark";
                mark.dir = "ltr";
                mark.dataset.userContent = "";
                tab.append(mark);
            }
            const label = document.createElement("span");
            label.className = "step-bar__label";
            const title = part.querySelector(":scope > legend [data-step-title]") || part.querySelector(":scope > legend > span:last-child") || part.querySelector(":scope > legend");
            label.textContent = title.textContent.trim();
            for (const name of ["textEn", "textAr"]) if (title.dataset[name]) label.dataset[name] = title.dataset[name];
            tab.append(label);
            item.append(tab);
            bar.append(item);
            tab.addEventListener("click", () => {
                if (editing || index <= current) show(index, true);
                else while (current < index && forward());
            });
            part.tabIndex = -1;
            return tab;
        });
        parts[0].before(bar);
        const previous = button("Previous"), next = button("Next", "btn btn--primary");
        if (!editing) {
            footer.prepend(previous);
            submit.before(next);
        }
        form.classList.add("is-stepped");
        let current = 0;

        function show(index, focus = false) {
            current = index;
            const last = index === parts.length - 1;
            parts.forEach((part, place) => part.classList.toggle("is-other-step", place !== index));
            tabs.forEach((tab, place) => {
                if (place === index) tab.setAttribute("aria-current", "step");
                else tab.removeAttribute("aria-current");
                tab.parentElement.classList.toggle("is-done", !editing && place < index);
                const mark = tab.querySelector(".step-bar__mark");
                if (mark) mark.textContent = place < index ? "✓" : place + 1;
            });
            if (!editing) {
                previous.hidden = index === 0;
                next.hidden = last;
                submit.hidden = !last;
            }
            if (!focus) return;
            parts[index].focus({ preventScroll: true });
            if (bar.getBoundingClientRect().top < 0) bar.scrollIntoView();
        }
        function forward() {
            const part = parts[current];
            const wrong = [...part.querySelectorAll("input,select,textarea")].find(field => field.willValidate && !field.checkValidity());
            if (wrong) { wrong.reportValidity(); return false; }
            if (!part.dispatchEvent(new CustomEvent("roamly:step", { bubbles: true, cancelable: true }))) return false;
            show(current + 1, true);
            return true;
        }
        previous.addEventListener("click", () => show(current - 1, true));
        next.addEventListener("click", forward);
        form.addEventListener("keydown", event => {
            if (editing || event.key !== "Enter" || event.isComposing || !event.target.matches("input") || current === parts.length - 1) return;
            event.preventDefault();
            forward();
        });
        // A field that stops the form from being sent must be on screen.
        let shown = false;
        form.addEventListener("invalid", event => {
            if (shown) return;
            shown = true;
            setTimeout(() => { shown = false; });
            const index = parts.findIndex(part => part.contains(event.target));
            if (index >= 0 && index !== current) show(index);
        }, true);
        show(0);
    });

    // On a phone the account pages sit on one scrolling line; keep the open one in sight.
    const strip = document.querySelector(".traveler-account-nav");
    const here = strip?.querySelector("[aria-current]");
    if (here && strip.scrollWidth > strip.clientWidth) here.scrollIntoView({ inline: "center", block: "nearest" });

    const reveal = () => {
        const element = target();
        if (element && reveals.map(open => open(element)).includes(true)) element.scrollIntoView();
    };
    window.addEventListener("hashchange", reveal);
    // A link to the section already in the address does not change it, so open the section here.
    document.addEventListener("click", event => {
        const link = event.target.closest('a[href^="#"]');
        if (link && link.hash === location.hash && !event.defaultPrevented) reveal();
    });
    reveal();
})();
