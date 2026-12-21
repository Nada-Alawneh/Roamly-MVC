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
    const language = () => document.documentElement.lang === "ar" ? "ar" : "en";
    const drafts = new Map();
    let lastError = "";
    let busy = false;

    function render() {
        const draft = drafts.get(language());
        const failure = lastError;
        result.hidden = !draft;
        output.textContent = draft || "";
        error.hidden = !failure;
        error.textContent = failure ? (window.RoamlyI18n?.translate(failure) || failure) : "";
    }

    document.addEventListener("roamly:languagechange", render);
    form.addEventListener("submit", async event => {
        event.preventDefault();
        if (busy) return;
        const locale = language();
        const fields = new FormData(form);
        fields.set("language", locale);
        busy = true;
        button.disabled = true;
        progress.hidden = false;
        lastError = "";
        drafts.delete(locale);
        render();
        try {
            const response = await fetch(form.action, { method:"POST", body:fields, headers:{ Accept:"application/json" } });
            const payload = response.headers.get("content-type")?.includes("application/json") ? await response.json() : {};
            if (response.ok && payload.answer) drafts.set(locale, payload.answer);
            else lastError = payload.error || (response.status === 429
                ? "Too many requests. Please try again shortly."
                : "The AI assistant is unavailable. You can continue manually.");
        } catch {
            lastError = "The AI assistant is unavailable. You can continue manually.";
        } finally {
            busy = false;
            button.disabled = false;
            progress.hidden = true;
            render();
        }
    });
})();