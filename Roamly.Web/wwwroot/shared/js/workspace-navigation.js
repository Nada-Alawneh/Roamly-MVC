(() => {
    const toggle = document.querySelector("[data-workspace-nav-toggle]");
    const rail = document.querySelector("[data-workspace-rail]");
    const account = document.querySelector("[data-workspace-account]");
    function setRail(open) {
        if (!toggle || !rail) return;
        rail.classList.toggle("is-open", open);
        toggle.setAttribute("aria-expanded", String(open));
    }

    toggle?.addEventListener("click", () => {
        const open = toggle.getAttribute("aria-expanded") !== "true";
        if (open && account) account.open = false;
        setRail(open);
        if (open) rail?.querySelector("nav a")?.focus();
    });
    rail?.addEventListener("click", event => {
        if (event.target.closest("a")) setRail(false);
    });
    document.addEventListener("click", event => {
        if (account && !account.contains(event.target)) account.open = false;
        if (rail && !rail.contains(event.target) && !toggle?.contains(event.target)) setRail(false);
    });
    document.addEventListener("keydown", event => {
        if (event.key !== "Escape" || event.defaultPrevented) return;
        if (account?.open) {
            account.open = false;
            account.querySelector("summary").focus();
        } else if (toggle?.getAttribute("aria-expanded") === "true") {
            setRail(false);
            toggle.focus();
        }
    });
    window.matchMedia("(max-width: 820px)").addEventListener("change", () => setRail(false));
    // Older notifications point at sections that now have their own page.
    const moved = {
        "#supplier-profile": "/supplierDashboard/catalog/profile", "#supplier-bookings-title": "/supplierDashboard/catalog/bookings",
        "#supplier-team-title": "/supplierDashboard/catalog/team", "#agency-profile": "/agencyDashboard/package-studio/profile",
        "#agency-bookings-title": "/agencyDashboard/package-studio/bookings"
    };
    const reveal = () => {
        const id = location.hash.slice(1);
        const target = id && document.getElementById(id);
        if (target instanceof HTMLDetailsElement) target.open = true;
        else if (!target && moved[location.hash]) location.replace(moved[location.hash]);
    };
    window.addEventListener("hashchange", reveal);
    document.addEventListener("click", event => {
        const link = event.target.closest('a[href^="#"]');
        if (link && link.hash === location.hash) reveal();
    });
    reveal();
})();
