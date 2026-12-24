document.querySelectorAll("[data-ai-language]").forEach(field => {
    field.form.addEventListener("submit", () => field.value = document.documentElement.lang === "ar" ? "ar" : "en");
});

(() => {
    const chat = document.querySelector("[data-chat]");
    const form = chat?.querySelector("[data-assistant-form]");
    if (!form) return;
    const log = chat.querySelector("[data-chat-log]");
    const question = form.querySelector("[name=question]");
    const record = form.querySelector("[name=recordId]");
    const previous = form.querySelector("[name=previousQuestion]");
    const send = form.querySelector("[data-ai-submit]");
    const storageKey = `roamly-chat:${chat.dataset.chat}`;
    const arabic = () => document.documentElement.lang === "ar";
    let busy = false;
    let history = [];
    try { history = JSON.parse(sessionStorage.getItem(storageKey)) || []; } catch { history = []; }

    const scrollToEnd = () => log.scrollTop = log.scrollHeight;
    function bubble(entry) {
        const item = document.createElement("li");
        item.className = `chat__message chat__message--${entry.from}`;
        const text = document.createElement("p");
        text.dir = "auto";
        // Messages keep the language they were written in.
        text.dataset.userContent = "";
        text.textContent = entry.text;
        item.append(text);
        if (entry.hotelArea) {
            const map = document.createElement("div");
            map.className = "hotel-map";
            map.dataset.area = entry.hotelArea;
            item.append(map);
            window.RoamlyHotelMap?.(map, true);
        }
        log.append(item);
        return item;
    }
    function remember(entry) {
        history = [...history, entry].slice(-40);
        sessionStorage.setItem(storageKey, JSON.stringify(history));
        const item = bubble(entry);
        if (entry.from === "user") scrollToEnd();
        else log.scrollTop += item.getBoundingClientRect().top - log.getBoundingClientRect().top - 12;
    }
    history.forEach(bubble);
    scrollToEnd();

    chat.querySelector("[data-chat-new]").addEventListener("click", () => {
        if (busy) return;
        history = [];
        previous.value = "";
        sessionStorage.removeItem(storageKey);
        log.querySelectorAll(".chat__message:not([data-chat-welcome])").forEach(item => item.remove());
        question.focus();
    });
    chat.querySelectorAll("[data-assistant-prompt]").forEach(prompt => prompt.addEventListener("click", () => {
        if (busy) return;
        if (prompt.dataset.needsRecord) {
            if (record && !record.value && record.options.length === 2) record.selectedIndex = 1;
            if (!record?.value) {
                remember({ from: "assistant", text: arabic() ? "اختار السجل من خانة «عن» فوق مربع الكتابة، وبعدين اسأل." : "Choose a record in the About box above the message field, then ask again." });
                record?.focus();
                return;
            }
        }
        question.value = arabic() ? prompt.dataset.textAr : prompt.dataset.textEn;
        form.requestSubmit(send);
    }));
    question.addEventListener("keydown", event => {
        if (event.key !== "Enter" || event.shiftKey || event.isComposing) return;
        event.preventDefault();
        form.requestSubmit(send);
    });
    form.addEventListener("submit", async event => {
        event.preventDefault();
        const text = question.value.trim();
        if (busy || !text) return;
        const fields = new FormData(form);
        fields.set("question", text);
        fields.set("language", arabic() ? "ar" : "en");
        busy = true;
        send.disabled = true;
        remember({ from: "user", text });
        question.value = "";
        const waiting = bubble({ from: "assistant", text: arabic() ? "عم بجهّز الجواب…" : "Preparing the answer…" });
        waiting.classList.add("chat__message--waiting");
        scrollToEnd();
        let reply;
        try {
            const response = await fetch(form.action, { method: "POST", body: fields, headers: { Accept: "application/json" } });
            const payload = response.headers.get("content-type")?.includes("application/json") ? await response.json() : {};
            if (response.ok && payload.answer) reply = { from: "assistant", text: payload.answer, hotelArea: payload.hotelArea };
            else {
                const failure = payload.error || (response.status === 429
                    ? "Too many requests. Please try again shortly."
                    : "The AI assistant is unavailable. You can continue manually.");
                reply = { from: "assistant", text: window.RoamlyI18n?.translate(failure) || failure };
            }
        } catch {
            const failure = "The AI assistant is unavailable. You can continue manually.";
            reply = { from: "assistant", text: window.RoamlyI18n?.translate(failure) || failure };
        }
        waiting.remove();
        previous.value = text;
        busy = false;
        send.disabled = false;
        remember(reply);
        question.focus({ preventScroll: true });
    });
})();
