// The bell closes like any menu: a press outside it, or Escape.
(() => {
    const bell = document.querySelector("[data-notice-bell]");
    if (!bell) return;
    document.addEventListener("click", event => { if (!bell.contains(event.target)) bell.open = false; });
    document.addEventListener("keydown", event => {
        if (event.key !== "Escape" || !bell.open) return;
        bell.open = false;
        bell.querySelector("summary").focus();
    });
    // Mark all as read without leaving the page. The notifications page itself reloads, to show its rows as read.
    const all = bell.querySelector("[data-read-all]");
    all?.addEventListener("submit", async event => {
        if (location.pathname.toLowerCase() === "/inbox/notifications") return;
        event.preventDefault();
        const button = all.querySelector("button");
        const error = bell.querySelector("[data-read-error]");
        button.disabled = true;
        error.hidden = true;
        try {
            const answer = await fetch(all.action, { method: "POST", body: new FormData(all) });
            if (!answer.ok || !answer.url.toLowerCase().endsWith("/inbox/notifications")) throw new Error();
            bell.querySelector(".notice-bell__count")?.remove();
            bell.querySelectorAll(".is-unread").forEach(row => row.classList.remove("is-unread"));
            all.remove();
            bell.querySelector("summary").focus();
        } catch {
            error.hidden = false;
            button.disabled = false;
        }
    });
})();
