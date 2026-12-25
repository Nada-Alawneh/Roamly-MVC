for (const video of document.querySelectorAll("[data-about-video]")) {
    const bar = document.createElement("div");
    bar.className = "about-film-controls";
    bar.setAttribute("data-localized-content", "");
    bar.innerHTML = '<button type="button"></button><input type="range" min="0" max="100" value="0" step="0.1"><button type="button"></button>';
    const [play, progress, mute] = bar.children;
    const ar = () => document.documentElement.lang === "ar";
    function refresh() {
        play.textContent = video.paused ? (ar() ? "شغّل" : "Play") : (ar() ? "أوقف مؤقتًا" : "Pause");
        mute.textContent = video.muted ? (ar() ? "شغّل الصوت" : "Unmute") : (ar() ? "اكتم الصوت" : "Mute");
        progress.setAttribute("aria-label", ar() ? "موضع التشغيل" : "Playback position");
        progress.disabled = !Number.isFinite(video.duration);
        progress.value = progress.disabled ? 0 : video.currentTime / video.duration * 100;
    }

    const status = document.createElement("span");
    status.setAttribute("role", "status");
    status.className = "sr-only";
    bar.append(status);
    play.addEventListener("click", async () => {
        status.textContent = "";
        if (!video.paused) { video.pause(); return; }
        try { await video.play(); }
        catch { status.textContent = ar() ? "تعذّر تشغيل الفيديو." : "Could not play the video."; }
    });
    video.addEventListener("play", () => {
        document.querySelectorAll("[data-about-video]").forEach(other => {
            if (other !== video) other.pause();
        });
    });
    progress.addEventListener("input", () => {
        if (Number.isFinite(video.duration)) video.currentTime = Number(progress.value) / 100 * video.duration;
    });
    mute.addEventListener("click", () => { video.muted = !video.muted; });
    for (const event of ["play", "pause", "loadedmetadata", "timeupdate", "volumechange", "ended"]) {
        video.addEventListener(event, refresh);
    }
    document.addEventListener("roamly:languagechange", () => { status.textContent = ""; refresh(); });
    video.after(bar);
    video.controls = false;
    refresh();
}