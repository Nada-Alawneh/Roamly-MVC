document.querySelectorAll("[data-service-editor]").forEach(form => {
    for (const field of form.querySelectorAll("[data-service-ar]")) {
        const english = field.value;
        const update = () => {
            if (field.dataset.edited) return;
            field.value = document.documentElement.lang === "ar" && field.dataset.serviceAr ? field.dataset.serviceAr : english;
        };
        field.addEventListener("input", () => field.dataset.edited = "true");
        document.addEventListener("roamly:languagechange", update);
        update();
    }
});

function openServiceEditor() {
    const id = location.hash.slice(1);
    const editor = id === "new-service" ? document.getElementById(id) :
        /^service-[a-f0-9-]{36}$/i.test(id) ? document.getElementById(id)?.querySelector("details") : null;
    if (editor) editor.open = true;
}
window.addEventListener("hashchange", openServiceEditor);
openServiceEditor();

const serviceChat = document.querySelector("[data-service-chat]");
if (serviceChat) {
    const messages = document.querySelector("[data-service-messages]");
    const panel = document.querySelector("[data-service-draft-panel]");
    const draftForm = document.querySelector("[data-service-draft]");
    const message = serviceChat.elements.namedItem("question");
    const send = serviceChat.querySelector("button");
    const save = draftForm.querySelector("button");
    const progress = serviceChat.querySelector("[data-service-progress]");
    const keys = ["title", "description", "placeId", "branchId", "capacity", "price", "pricingUnit", "availability"];
    const numeric = new Set(["placeId", "branchId", "capacity", "price"]);
    const field = key => draftForm.elements.namedItem(key);

    function addLine(text, mine) {
        const line = document.createElement("li");
        line.className = mine ? "inbox-message inbox-message--mine" : "inbox-message";
        const body = document.createElement("p");
        body.dir = "auto";
        body.dataset.userContent = "";
        body.textContent = text;
        line.append(body);
        messages.append(line);
        messages.scrollTop = messages.scrollHeight;
    }

    serviceChat.addEventListener("submit", async event => {
        event.preventDefault();
        if (send.disabled) return;
        const text = message.value.trim();
        if (!text) return;
        const arabic = document.documentElement.lang === "ar";
        if (!panel.hidden && /^(?:اعتمدها|اعتمد المسودة|approve draft|approve and save)[.!؟]?$/i.test(text)) {
            draftForm.requestSubmit(save);
            return;
        }
        const data = new FormData(serviceChat);
        data.set("language", arabic ? "ar" : "en");
        data.set("question", text);
        if (!panel.hidden) data.set("previousDraft", JSON.stringify(Object.fromEntries(keys.map(key => {
            const value = field(key).value;
            return [key, value && numeric.has(key) ? Number(value) : value || null];
        }))));
        addLine(text, true);
        message.value = "";
        send.disabled = save.disabled = true;
        progress.hidden = false;
        try {
            const response = await fetch(serviceChat.action, { method: "POST", body: data });
            if (!response.ok) throw new Error("Service assistant unavailable");
            const result = await response.json();
            addLine(result.message, false);
            if (result.draft) {
                keys.forEach(key => field(key).value = result.draft[key] ?? "");
                panel.hidden = false;
            }
        } catch {
            addLine(arabic ? "ما قدر المساعد يرد هسا. بتقدر تكمّل تعديل مسودتك أو تجرّب مرة ثانية."
                : "The assistant is unavailable right now. You can keep editing your draft or try again.", false);
            message.value = text;
        } finally {
            send.disabled = save.disabled = false;
            progress.hidden = true;
            message.focus();
        }
    });
}
