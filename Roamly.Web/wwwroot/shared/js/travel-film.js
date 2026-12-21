function createTravelFilm(id, title) {
    const player = document.createElement("iframe");
    player.src = "https://www.youtube-nocookie.com/embed/" + id + "?autoplay=1&playsinline=1";
    player.title = title;
    player.allow = "autoplay; encrypted-media; picture-in-picture; fullscreen";
    player.allowFullscreen = true;
    player.referrerPolicy = "strict-origin-when-cross-origin";
    return player;
}

document.querySelectorAll("[data-roamly-film]").forEach(dialog => {
    const screen = dialog.querySelector("[data-film-player]");
    const id = dialog.dataset.roamlyFilm;
    if (!screen || !/^[\w-]{11}$/.test(id)) return;
    for (const trigger of document.querySelectorAll("[data-film-open]")) {
        if (trigger.dataset.filmOpen !== dialog.id) continue;
        trigger.addEventListener("click", () => {
            if (dialog.open) return;
            screen.replaceChildren(createTravelFilm(id, dialog.querySelector("h2").textContent.trim()));
            dialog.showModal();
        });
    }
    dialog.addEventListener("close", () => screen.replaceChildren());
});

const inlineHero = document.querySelector("[data-inline-film]");
if (inlineHero) {
    const id = inlineHero.dataset.inlineFilm;
    const player = inlineHero.querySelector("[data-inline-player]");
    const frame = inlineHero.querySelector("[data-inline-frame]");
    const open = inlineHero.querySelector("[data-inline-open]");
    const close = inlineHero.querySelector("[data-inline-close]");
    if (/^[\w-]{11}$/.test(id) && player && frame && open && close) {
        open.addEventListener("click", () => {
            player.replaceChildren(createTravelFilm(id, open.textContent.trim()));
            frame.hidden = false;
            inlineHero.classList.add("jordan-film--playing");
            open.setAttribute("aria-expanded", "true");
            close.focus();
        });
        close.addEventListener("click", () => {
            player.replaceChildren();
            frame.hidden = true;
            inlineHero.classList.remove("jordan-film--playing");
            open.setAttribute("aria-expanded", "false");
            open.focus();
        });
    }
}
