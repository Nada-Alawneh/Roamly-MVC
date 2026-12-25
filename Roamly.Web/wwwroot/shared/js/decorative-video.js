(() => {
  const motion = window.matchMedia("(prefers-reduced-motion: reduce)");
  const translate = (text) => window.RoamlyI18n?.translate(text) || text;

  for (const video of document.querySelectorAll("video[data-decorative-video]")) {
    const section = video.closest("section");
    if (!section) continue;
    // The home film plays quietly on its own; it stays still for people who ask their device for less motion.
    if (video.dataset.decorativeVideo === "plain") {
      if (!motion.matches) video.play().catch(() => {});
      motion.addEventListener("change", () => motion.matches ? video.pause() : video.play().catch(() => {}));
      continue;
    }

    if (getComputedStyle(section).position === "static") section.classList.add("decorative-video-container");
    const button = document.createElement("button");
    button.type = "button";
    button.className = "decorative-video-toggle";
    section.append(button);

    const update = () => {
      button.textContent = translate(video.paused ? "Play background video" : "Pause background video");
    };
    const play = () => video.play().catch(update);
    button.addEventListener("click", () => {
      if (video.paused) play();
      else video.pause();
    });
    video.addEventListener("play", update);
    video.addEventListener("pause", update);
    motion.addEventListener("change", () => { if (motion.matches) video.pause(); });
    document.addEventListener("roamly:languagechange", update);
    update();
    if (!motion.matches) play();
  }
})();
