document.querySelectorAll("[data-ai-language]").forEach(field => {
    field.form.addEventListener("submit", event => {
        field.value = document.documentElement.lang === "ar" ? "ar" : "en";
        if (!event.submitter?.hasAttribute("data-ai-submit")) return;
        const progress = field.form.querySelector("[data-ai-progress]");
        if (progress) progress.hidden = false;
    });
});

(() => {
    const form = document.querySelector("[data-assistant-form]");
    if (!form) return;
    const output = document.querySelector("[data-assistant-answer]");
    const result = document.querySelector("[data-assistant-result]");
    const error = document.querySelector("[data-assistant-error]");
    const button = form.querySelector("[data-ai-submit]");
    const progress = form.querySelector("[data-ai-progress]");
    const empty = document.querySelector("[data-assistant-empty]");
    const question = form.querySelector("[name=question]");
    const record = form.querySelector("[name=recordId]");
    const hotelsButton = form.querySelector("[data-find-hotels]");
    const hotelDrafts = new Map();
    const prompts = form.querySelectorAll("[data-assistant-prompt]");
    const language = () => document.documentElement.lang === "ar" ? "ar" : "en";
    const drafts = new Map();
    let lastError = "";
    let busy = false;

    function render() {
        const draft = drafts.get(language());
        const failure = lastError;
        const hotels = hotelDrafts.get(language());
        window.RoamlyAssistantHotels?.(hotels?.list, hotels?.fallback);
        result.hidden = !draft;
        if (empty) empty.hidden = Boolean(draft || hotels || failure || busy);
        output.textContent = draft || "";
        error.hidden = !failure;
        error.textContent = failure ? (window.RoamlyI18n?.translate(failure) || failure) : "";
    }

    document.addEventListener("roamly:languagechange", render);
    record?.addEventListener("change", () => {
        drafts.clear();
        hotelDrafts.clear();
        lastError = "";
        render();
    });
    prompts.forEach(prompt => prompt.addEventListener("click", () => {
        if (busy) return;
        if (record && !record.value) {
            record.reportValidity();
            return;
        }
        question.value = language() === "ar" ? prompt.dataset.textAr : prompt.dataset.textEn;
        form.requestSubmit(button);
    }));
    form.addEventListener("submit", async event => {
        event.preventDefault();
        if (busy) return;
        const locale = language();
        const fields = new FormData(form);
        fields.set("language", locale);
        if (event.submitter === hotelsButton) fields.set("findHotels", "true");
        busy = true;
        button.disabled = true;
        if (hotelsButton) hotelsButton.disabled = true;
        question.readOnly = true;
        if (record) record.disabled = true;
        prompts.forEach(prompt => prompt.disabled = true);
        progress.hidden = false;
        lastError = "";
        drafts.delete(locale);
        hotelDrafts.delete(locale);
        render();
        try {
            const response = await fetch(form.action, { method:"POST", body:fields, headers:{ Accept:"application/json" } });
            const payload = response.headers.get("content-type")?.includes("application/json") ? await response.json() : {};
            if (response.ok && Array.isArray(payload.hotels)) hotelDrafts.set(locale, { list:payload.hotels });
            else if (payload.error === "Hotel search is unavailable. You can look up this location on Google Maps.") {
                hotelDrafts.set(locale, { fallback:String(fields.get("question")) });
                lastError = payload.error;
            }
            else if (response.ok && payload.answer) drafts.set(locale, payload.answer);
            else lastError = payload.error || (response.status === 429
                ? "Too many requests. Please try again shortly."
                : "The AI assistant is unavailable. You can continue manually.");
        } catch {
            lastError = "The AI assistant is unavailable. You can continue manually.";
        } finally {
            busy = false;
            button.disabled = false;
            if (hotelsButton) hotelsButton.disabled = false;
            question.readOnly = false;
            if (record) record.disabled = false;
            prompts.forEach(prompt => prompt.disabled = false);
            progress.hidden = true;
            render();
            if (locale === language() && window.matchMedia("(max-width: 50rem)").matches) {
                const visibleResponse = hotelDrafts.has(locale) ? document.querySelector("[data-hotel-results]") : !result.hidden ? result : !error.hidden ? error : null;
                visibleResponse?.scrollIntoView({ block: "nearest" });
            }
        }
    });
})();
