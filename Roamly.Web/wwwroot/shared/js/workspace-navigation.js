(() => {
    const toggle = document.querySelector("[data-workspace-nav-toggle]");
    const rail = document.querySelector("[data-workspace-rail]");
    const account = document.querySelector("[data-workspace-account]");
    try {
        const email = account?.dataset.profileEmail;
        const photo = email && JSON.parse(localStorage.getItem("roamlyUserProfile:" + email) || "{}").avatar;
        if (typeof photo === "string" && /^data:image\/(?:jpeg|png|webp|gif);base64,[a-z0-9+/=]+$/i.test(photo)) {
            const avatar = account.querySelector(".workspace-account__avatar");
            avatar.style.backgroundImage = 'url("' + photo + '")';
            avatar.textContent = "";
        }
    } catch {
        // The account initials are available without a local profile photo.
    }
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
    const revealProfile = () => {
        if (!["#hosting-profile", "#supplier-profile", "#agency-profile"].includes(location.hash)) return;
        const profile = document.getElementById(location.hash.slice(1));
        if (profile instanceof HTMLDetailsElement) profile.open = true;
    };
    window.addEventListener("hashchange", revealProfile);
    revealProfile();
})();
