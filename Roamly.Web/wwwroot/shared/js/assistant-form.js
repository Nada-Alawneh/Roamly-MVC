document.querySelectorAll("[data-ai-language]").forEach(field => {
    field.form.addEventListener("submit", () => field.value = document.documentElement.lang === "ar" ? "ar" : "en");
});

(() => {
    const chat = document.querySelector("[data-chat]");
    const form = chat?.querySelector("[data-assistant-form]");
    if (!form) return;
    const log = chat.querySelector("[data-chat-log]");
    const scroller = chat.querySelector("[data-chat-scroll]");
    const welcome = chat.querySelector("[data-chat-welcome]");
    const question = form.querySelector("[name=question]");
    const chatId = form.querySelector("[name=chatId]");
    const record = form.querySelector("[name=recordId]");
    // A local host never chooses a record: help with a reply is about her latest request, and every other question about her whole account.
    const pickFirst = Boolean(record?.closest("[data-pick-first]"));
    const send = form.querySelector("[data-ai-submit]");
    const token = () => form.querySelector("[name=__RequestVerificationToken]").value;
    const arabic = () => document.documentElement.lang === "ar";
    const say = text => window.RoamlyI18n?.translate(text) || text;
    let busy = false;

    const scrollToEnd = () => scroller.scrollTop = scroller.scrollHeight;

    // Answers are plain text with "- " points, "1. " steps and headings ending in a colon. Built as elements, never as HTML.
    function render(box, text) {
        box.textContent = "";
        let list = null;
        for (const raw of text.split("\n")) {
            const line = raw.trim().replace(/\*\*/g, "");
            const point = line.match(/^([-•*]|\d+[.)]|[١-٩][.)])\s+(.*)$/);
            if (point) {
                const tag = /^[-•*]/.test(point[1]) ? "UL" : "OL";
                if (list?.tagName !== tag) { list = document.createElement(tag); box.append(list); }
                const item = document.createElement("li");
                item.textContent = point[2];
                list.append(item);
                continue;
            }
            list = null;
            if (!line) continue;
            const paragraph = document.createElement(line.length < 60 && /[:：]$/.test(line) ? "h3" : "p");
            paragraph.textContent = line;
            box.append(paragraph);
        }
    }
    function addMap(item, area) {
        const map = document.createElement("div");
        map.className = "hotel-map";
        map.dataset.area = area;
        item.append(map);
        window.RoamlyHotelMap?.(map, true);
    }
    function copyButton(item, text) {
        const button = document.createElement("button");
        button.type = "button";
        button.className = "chat__copy";
        button.textContent = say("Copy");
        button.addEventListener("click", async () => {
            await navigator.clipboard?.writeText(text);
            button.textContent = say("Copied");
        });
        item.append(button);
    }
    // Pages where this role can act on the answer. They come from the server, never from the model's text.
    function addActions(item, actions) {
        if (!actions?.length) return;
        const row = document.createElement("div");
        row.className = "chat__actions";
        for (const action of actions) {
            const link = document.createElement("a");
            link.className = "btn btn--soft";
            link.href = action.url;
            link.dataset.textEn = action.en;
            link.dataset.textAr = action.ar;
            link.textContent = arabic() ? action.ar : action.en;
            row.append(link);
        }
        item.append(row);
    }
    function bubble(from, text) {
        const item = document.createElement("li");
        item.className = `chat__message chat__message--${from}`;
        const box = document.createElement("div");
        box.dir = "auto";
        // Messages keep the language they were written in.
        box.dataset.userContent = "";
        if (from === "user") box.textContent = text; else render(box, text);
        item.append(box);
        log.append(item);
        return item;
    }
    log.querySelectorAll(".chat__message").forEach(item => {
        const box = item.firstElementChild;
        if (!item.classList.contains("chat__message--assistant")) return;
        const text = box.textContent;
        render(box, text);
        if (item.dataset.actions) addActions(item, JSON.parse(item.dataset.actions));
        copyButton(item, text);
        if (item.dataset.area) addMap(item, item.dataset.area);
    });
    scrollToEnd();

    function newChat() {
        if (busy) return;
        chatId.value = "";
        log.textContent = "";
        welcome.hidden = false;
        chat.querySelectorAll("[data-chat-row]").forEach(row => row.classList.remove("is-current"));
        history.replaceState(null, "", "/assistant");
        question.focus();
    }
    chat.querySelector("[data-chat-new]").addEventListener("click", newChat);
    chat.querySelector("[data-chat-toggle]").addEventListener("click", event => {
        const open = chat.classList.toggle("chat--recent");
        event.currentTarget.setAttribute("aria-expanded", String(open));
    });

    function post(url, fields) {
        const body = new FormData();
        body.set("__RequestVerificationToken", token());
        Object.entries(fields || {}).forEach(([name, value]) => body.set(name, value));
        return fetch(url, { method: "POST", body });
    }
    chat.querySelector("[data-chat-recent]").addEventListener("click", async event => {
        const button = event.target.closest("button");
        const row = button?.closest("[data-chat-row]");
        if (!row) return;
        const link = row.querySelector("a");
        const id = row.dataset.chatRow;
        if (button.hasAttribute("data-chat-rename")) {
            const input = document.createElement("input");
            input.value = link.textContent.trim();
            input.maxLength = 80;
            input.dir = "auto";
            input.setAttribute("aria-label", say("Rename chat"));
            link.hidden = true;
            row.prepend(input);
            input.focus();
            input.select();
            let done = false;
            const finish = async keep => {
                if (done) return;
                done = true;
                const title = input.value.trim();
                if (keep && title && (await post(`/assistant/chats/${id}/rename`, { title })).ok) link.textContent = title;
                input.remove();
                link.hidden = false;
            };
            input.addEventListener("keydown", key => {
                if (key.key === "Enter") finish(true);
                if (key.key === "Escape") finish(false);
            });
            input.addEventListener("blur", () => finish(true));
            return;
        }
        // Delete asks once, on the same button.
        if (!button.classList.contains("is-asking")) {
            button.classList.add("is-asking");
            button.textContent = say("Delete?");
            setTimeout(() => { button.classList.remove("is-asking"); button.textContent = "✕"; }, 4000);
            return;
        }
        if (!(await post(`/assistant/chats/${id}/delete`)).ok) return;
        const group = row.closest("[data-chat-group]");
        row.remove();
        group.hidden = !group.querySelector("[data-chat-row]");
        chat.querySelector("[data-chat-none]").hidden = Boolean(chat.querySelector("[data-chat-row]"));
        if (chatId.value === id) newChat();
    });

    function listChat(id, title) {
        let row = chat.querySelector(`[data-chat-row="${id}"]`);
        const today = chat.querySelector('[data-chat-group="Today"]');
        if (!row) {
            row = document.createElement("li");
            row.dataset.chatRow = id;
            const link = document.createElement("a");
            link.href = `/assistant?chat=${id}`;
            link.dir = "auto";
            link.dataset.userContent = "";
            link.textContent = title;
            row.append(link);
            for (const [mark, name, icon] of [["chatRename", "Rename chat", "✎"], ["chatDelete", "Delete chat", "✕"]]) {
                const button = document.createElement("button");
                button.type = "button";
                button.dataset[mark] = "";
                button.textContent = icon;
                button.title = say(name);
                button.setAttribute("aria-label", say(name));
                row.append(button);
            }
        }
        chat.querySelectorAll("[data-chat-row]").forEach(item => item.classList.toggle("is-current", item === row));
        today.querySelector("ul").prepend(row);
        today.hidden = false;
        chat.querySelector("[data-chat-none]").hidden = true;
    }

    chat.querySelectorAll("[data-assistant-prompt]").forEach(prompt => prompt.addEventListener("click", () => {
        if (busy) return;
        if (prompt.dataset.needsRecord && record && !record.value) record.selectedIndex = 1;
        question.value = arabic() ? prompt.dataset.ar : prompt.dataset.en;
        form.requestSubmit(send);
    }));
    question.addEventListener("keydown", event => {
        if (event.key !== "Enter" || event.shiftKey || event.isComposing) return;
        event.preventDefault();
        form.requestSubmit(send);
    });
    question.addEventListener("input", () => {
        question.style.height = "auto";
        question.style.height = `${Math.min(question.scrollHeight, 160)}px`;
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
        welcome.hidden = true;
        bubble("user", text);
        question.value = "";
        question.style.height = "auto";
        if (pickFirst) record.value = "";
        const waiting = bubble("assistant", say("Preparing the answer…"));
        waiting.classList.add("chat__message--waiting");
        scrollToEnd();
        let answer, area, actions;
        try {
            const response = await fetch(form.action, { method: "POST", body: fields, headers: { Accept: "application/json" } });
            const payload = response.headers.get("content-type")?.includes("application/json") ? await response.json() : {};
            if (response.ok && payload.answer) {
                answer = payload.answer;
                area = payload.hotelArea;
                actions = payload.actions;
                chatId.value = payload.chatId;
                listChat(payload.chatId, payload.title);
                history.replaceState(null, "", `/assistant?chat=${payload.chatId}`);
            } else {
                answer = say(payload.error || (response.status === 429
                    ? "Too many requests. Please try again shortly."
                    : "The AI assistant is unavailable. You can continue manually."));
            }
        } catch {
            answer = say("The AI assistant is unavailable. You can continue manually.");
        }
        waiting.remove();
        const item = bubble("assistant", answer);
        addActions(item, actions);
        copyButton(item, answer);
        if (area) addMap(item, area);
        busy = false;
        send.disabled = false;
        scroller.scrollTop += item.getBoundingClientRect().top - scroller.getBoundingClientRect().top - 12;
        question.focus({ preventScroll: true });
    });
})();
