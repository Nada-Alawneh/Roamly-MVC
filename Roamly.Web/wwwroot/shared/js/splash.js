// The Roamly start screen: once per visit on the home page, and over any page that is slow to open.
(() => {
    const splash = document.querySelector("[data-splash]");
    const logo = splash.querySelector("[data-splash-logo]");
    const text = splash.querySelector("[data-splash-text]");
    const skip = splash.querySelector("[data-splash-skip]");
    const OPENING = 3500;   // the logo is built (1.5 s), then the plane flies one full turn
    const SLOW = 900;       // quicker pages open without the screen
    let timer = 0;

    const show = () => {
        clearTimeout(timer);
        // The part after # is new each time: the drawing starts from nothing without downloading it again.
        logo.src = logo.dataset.src + "#" + Date.now();
        splash.classList.remove("splash--leaving");
        splash.hidden = false;
        document.documentElement.classList.add("has-splash");
    };
    const hide = () => {
        clearTimeout(timer);
        if (splash.hidden) return;
        splash.classList.add("splash--leaving");
        document.documentElement.classList.remove("has-splash");
        timer = setTimeout(() => { splash.hidden = true; skip.hidden = true; text.textContent = ""; }, 450);
    };

    let seen = true;
    try { seen = sessionStorage.getItem("roamlySplash") === "1"; sessionStorage.setItem("roamlySplash", "1"); } catch { }
    const calm = matchMedia("(prefers-reduced-motion: reduce)").matches;
    if (splash.dataset.opening && !calm && !seen) {
        skip.hidden = false;
        let started = false;
        const start = () => { if (started) return; started = true; timer = setTimeout(hide, OPENING); };
        logo.addEventListener("load", start, { once: true });
        logo.addEventListener("error", hide, { once: true });
        show();
        setTimeout(start, 3000);
        skip.addEventListener("click", hide);
    }

    document.addEventListener("keydown", event => { if (event.key === "Escape") hide(); });

    const wait = message => {
        clearTimeout(timer);
        timer = setTimeout(() => {
            if (document.querySelector("dialog[open]")) return;
            text.textContent = message || "";
            show();
            timer = setTimeout(hide, 60000);   // never stays if the next page does not open
        }, SLOW);
    };
    // On window, so a page that handles the click or the form itself is left alone.
    window.addEventListener("click", event => {
        const link = event.target.closest?.("a[href]");
        if (!link || event.defaultPrevented || event.button || event.ctrlKey || event.metaKey || event.shiftKey || event.altKey) return;
        if ((link.target && link.target !== "_self") || link.hasAttribute("download") || link.origin !== location.origin) return;
        if (link.pathname === location.pathname && link.search === location.search && link.hash) return;
        wait();
    });
    window.addEventListener("submit", event => {
        const target = event.submitter?.formTarget || event.target.target;
        if (event.defaultPrevented || event.target.method === "dialog" || (target && target !== "_self")) return;
        wait(event.target.querySelector("[data-ai-progress] span")?.textContent);
    });
    window.addEventListener("pageshow", event => { if (event.persisted) hide(); });
})();
