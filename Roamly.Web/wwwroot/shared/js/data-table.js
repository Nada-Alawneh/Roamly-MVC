// Every record table works the same way: search, filters from the marked columns, sorting, pages, and stacked rows on a phone.
// Without this script the whole table stays readable. Loads before i18n.js, which translates the text added here.
(() => {
    const normalize = value => value.normalize("NFKD").replace(/\p{M}/gu, "").toLowerCase().trim();
    const make = (tag, className = "", text = "") => {
        const element = document.createElement(tag);
        if (className) element.className = className;
        if (text) element.textContent = text;
        return element;
    };

    document.querySelectorAll("[data-table]").forEach((frame, order) => {
        const table = frame.querySelector("table");
        const body = table?.tBodies[0];
        const rows = [...(body?.rows || [])];
        if (!rows.length) return;
        const heads = [...table.tHead.rows[0].cells];
        const size = Number(frame.dataset.tableSize) || 8;
        const key = frame.id || `table-${order}`;
        const saved = history.state?.tables?.[key] || {};
        const state = { page: saved.page || 0, query: saved.query || "", chosen: saved.chosen || {}, sort: saved.sort || null };
        const valueOf = (row, column) => row.cells[column].dataset.value ?? row.cells[column].textContent.trim();
        const records = rows.map(row => ({ row, values: heads.map((_, column) => valueOf(row, column)),
            groups: heads.map((_, column) => row.cells[column].dataset.group ?? valueOf(row, column)) }));

        // The address of the page may ask for a filter, such as accounts waiting for approval.
        heads.forEach((head, column) => {
            if (head.dataset.chosen && !(column in state.chosen) && records.some(record => record.groups[column] === head.dataset.chosen)) state.chosen[column] = head.dataset.chosen;
        });
        const bar = make("div", "table-tools"), top = make("div", "table-top");
        const controls = [];

        // One column can be shown as buttons with a count: the quickest way to what needs attention.
        heads.forEach((head, column) => {
            if (head.dataset.filter !== "chips") return;
            const known = (head.dataset.groups || "").split("|").filter(Boolean);
            const names = [...new Set([...known, ...records.map(record => record.groups[column])])]
                .filter(name => records.some(record => record.groups[column] === name));
            if (!names.length) return;
            const nav = make("div", "table-chips");
            nav.setAttribute("role", "group");
            nav.setAttribute("aria-label", head.textContent.trim());
            const buttons = ["", ...names].map(name => {
                const chip = make("button", "table-chip");
                const count = make("b", "", String(name ? records.filter(record => record.groups[column] === name).length : records.length));
                chip.type = "button";
                chip.append(make("span", "", name || "All"), " ", count);
                chip.addEventListener("click", () => choose(column, name));
                nav.append(chip);
                return [name, chip];
            });
            if (!(column in state.chosen) && names.includes(frame.dataset.tableStart)) state.chosen[column] = frame.dataset.tableStart;
            controls.push(() => buttons.forEach(([name, chip]) => chip.setAttribute("aria-pressed", String((state.chosen[column] || "") === name))));
            top.append(nav);
        });

        const searchLabel = make("label", "table-tools__search");
        const search = make("input", "input");
        search.type = "search";
        search.maxLength = 120;
        search.autocomplete = "off";
        search.placeholder = frame.dataset.search || "Search this list";
        searchLabel.append(make("span", "", "Search"), search);
        search.addEventListener("input", () => { state.query = search.value; state.page = 0; show(); });
        controls.push(() => { if (search.value !== state.query) search.value = state.query; });
        bar.append(searchLabel);

        heads.forEach((head, column) => {
            const mode = head.dataset.filter;
            if (mode === undefined || mode === "chips") return;
            const month = mode === "month";
            // A column kept for its filter alone leaves the table easier to read.
            if (mode === "only") { head.hidden = true; rows.forEach(row => { row.cells[column].hidden = true; }); }
            const read = record => month ? record.values[column].slice(0, 7) : record.groups[column];
            const found = new Map();
            records.forEach(record => { if (read(record) && !found.has(read(record))) found.set(read(record), record.row.cells[column]); });
            // Choices named in "data-always" are offered even with nothing in them.
            (head.dataset.always || "").split("|").filter(name => name && !found.has(name)).forEach(name => found.set(name, null));
            // Every marked column keeps its filter, so a table looks the same however many records it has.
            if (!found.size) return;
            const label = make("label"), select = make("select", "input");
            label.append(make("span", "", month ? "Month" : head.textContent.trim()), select);
            const all = make("option", "", "All");
            all.value = "";
            select.append(all);
            [...found].sort(([one], [two]) => month ? two.localeCompare(one) : 0).forEach(([value, cell]) => {
                const option = make("option", "", value);
                option.value = value;
                if (month && /^\d{4}-\d{2}$/.test(value)) {
                    const name = locale => new Date(`${value}-01T12:00:00`).toLocaleDateString(locale, { month: "long", year: "numeric" });
                    option.dataset.optionEn = name("en-GB");
                    option.dataset.optionAr = name("ar-JO");
                    select.append(option);
                    return;
                }
                const both = cell?.querySelector("[data-text-en][data-text-ar]");
                if (both) { option.dataset.optionEn = both.dataset.textEn; option.dataset.optionAr = both.dataset.textAr; }
                else if (cell?.querySelector("[data-user-content]")) option.dataset.userContent = "";
                select.append(option);
            });
            if (!month) {
                const known = (head.dataset.groups || "").split("|");
                const sort = () => {
                    const options = [...select.options].slice(1);
                    const shown = option => (document.documentElement.lang === "ar" ? option.dataset.optionAr : "") || option.textContent;
                    options.sort((one, two) => known.length > 1 ? known.indexOf(one.value) - known.indexOf(two.value)
                        : shown(one).localeCompare(shown(two), document.documentElement.lang || "en"));
                    select.append(...options);
                    select.value = state.chosen[column] || "";
                };
                sort();
                document.addEventListener("roamly:languagechange", () => setTimeout(sort));
            }
            select.addEventListener("change", () => choose(column, select.value));
            controls.push(() => { select.value = state.chosen[column] || ""; });
            head.dataset.reads = month ? "month" : "";
            bar.append(label);
        });

        const clear = make("button", "btn btn--soft table-tools__clear", "Clear filters");
        clear.type = "button";
        clear.addEventListener("click", () => { state.query = ""; state.chosen = {}; state.page = 0; show(); });
        bar.append(clear);
        top.append(bar);
        frame.prepend(top);

        // Column names, for phones where each row becomes a small card, and a button on each sortable column.
        heads.forEach((head, column) => {
            const title = head.textContent.trim();
            if (!head.querySelector(".sr-only")) rows.forEach(row => row.cells[column].prepend(make("span", "data-table__label", title)));
            if (head.dataset.sort === undefined || rows.length < 2) return;
            const button = make("button", "data-table__sort", title);
            button.type = "button";
            button.addEventListener("click", () => {
                state.sort = { column, down: state.sort?.column === column ? !state.sort.down : false };
                state.page = 0;
                show();
            });
            head.replaceChildren(button);
            controls.push(() => {
                if (state.sort?.column === column) head.setAttribute("aria-sort", state.sort.down ? "descending" : "ascending");
                else head.removeAttribute("aria-sort");
            });
        });

        const empty = make("p", "data-table__empty", "Nothing matches these filters.");
        empty.setAttribute("role", "status");
        table.after(empty);
        const pager = make("nav", "list-pager data-table__pager");
        pager.setAttribute("aria-label", "List pages");
        const previous = make("button", "btn btn--soft", "Previous"), next = make("button", "btn btn--soft", "Next"), position = make("span");
        previous.type = next.type = "button";
        position.dir = "ltr";
        position.dataset.userContent = "";
        pager.append(previous, position, next);
        frame.append(pager);
        previous.addEventListener("click", () => { state.page--; show(); });
        next.addEventListener("click", () => { state.page++; show(); });

        function choose(column, value) {
            if (value) state.chosen[column] = value;
            else state.chosen[column] = "";
            state.page = 0;
            show();
        }
        function matching() {
            const terms = normalize(state.query).split(/\s+/).filter(Boolean);
            let found = records.filter(record => {
                for (const [column, value] of Object.entries(state.chosen)) {
                    if (!value) continue;
                    if (heads[column].dataset.reads === "month" ? !record.values[column].startsWith(value) : record.groups[column] !== value) return false;
                }
                if (!terms.length) return true;
                // Search what is on screen and the original text, so either language finds the record.
                const text = normalize(`${record.row.textContent} ${record.values.join(" ")}`);
                return terms.every(term => text.includes(term));
            });
            if (state.sort) {
                const { column, down } = state.sort;
                const number = heads[column].dataset.sort === "number";
                found = [...found].sort((one, two) => (number ? Number(one.values[column]) - Number(two.values[column])
                    : one.values[column].localeCompare(two.values[column], undefined, { numeric: true })) * (down ? -1 : 1));
            }
            return found;
        }
        function show(remember = true) {
            const found = matching();
            const pages = Math.max(1, Math.ceil(found.length / size));
            state.page = Math.min(Math.max(state.page, 0), pages - 1);
            const first = state.page * size, visible = new Set(found.slice(first, first + size));
            body.append(...found.map(record => record.row));
            records.forEach(record => { record.row.hidden = !visible.has(record); });
            controls.forEach(update => update());
            clear.hidden = !state.query && !Object.values(state.chosen).some(Boolean);
            empty.hidden = found.length > 0;
            table.hidden = !found.length;
            pager.hidden = pages === 1;
            position.textContent = `${first + 1}–${Math.min(first + size, found.length)} / ${found.length}`;
            previous.disabled = state.page === 0;
            next.disabled = state.page === pages - 1;
            // Going back to this page finds the table as it was left.
            if (remember) history.replaceState({ ...history.state, tables: { ...history.state?.tables, [key]: state } }, "");
        }
        // A link to one record brings its row into sight and marks it, whatever the filters were.
        function reveal() {
            let id;
            try { id = decodeURIComponent(location.hash.slice(1)); } catch { return; }
            const record = id && records.find(item => item.row.id === id);
            if (!record) return;
            state.query = "";
            state.chosen = {};
            state.sort = null;
            state.page = Math.floor(records.indexOf(record) / size);
            body.append(...rows);
            show(false);
            rows.forEach(row => row.classList.toggle("is-target", row === record.row));
            setTimeout(() => record.row.scrollIntoView({ block: "center" }));
        }
        window.addEventListener("hashchange", reveal);
        frame.classList.add("is-ready");
        show(false);
        if (!saved.query && !saved.page) reveal();
    });

    // Short forms open in a window over the page instead of stretching the table.
    document.addEventListener("click", event => {
        const opener = event.target.closest("[data-open-dialog]");
        if (opener) { document.getElementById(opener.dataset.openDialog)?.showModal(); return; }
        if (event.target.closest("[data-close-dialog]") || event.target.matches("dialog.record-dialog")) event.target.closest("dialog").close();
    });
})();
