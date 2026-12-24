(() => {
    const normalize = value => value.normalize("NFKD").replace(/\p{M}/gu, "").toLowerCase().trim();
    document.querySelectorAll("[data-workspace-search]").forEach(search => {
        const list = document.getElementById(search.dataset.target);
        const input = search.querySelector("input");
        const empty = search.querySelector("[data-search-empty]");
        const records = [...(list?.querySelectorAll(":scope > [data-search-record]") || [])];
        if (!records.length) return;
        search.hidden = false;

        const filter = event => {
            const terms = normalize(input.value).split(/\s+/).filter(Boolean);
            let found = false;
            for (const record of records) {
                const text = normalize([...record.querySelectorAll("[data-search-text]")].map(field => field.textContent).join(" "));
                record.hidden = !terms.every(term => text.includes(term));
                found ||= !record.hidden;
            }
            empty.hidden = found;
            list.dispatchEvent(new CustomEvent("roamly:filtered", { detail: event?.type === "input" }));
        };

        input.addEventListener("input", filter);
        document.addEventListener("roamly:languagechange", filter);
        window.addEventListener("pageshow", filter);
        filter();
    });
})();
