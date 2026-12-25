(function () {
  "use strict";
  const chapters = [...document.querySelectorAll(".jordan-chapters > .jordan-chapter")];
  const continuation = document.getElementById("jordan-continuation");
  if (!chapters.length || !continuation) return;

  const batchSize = 4;
  const number = () => new Intl.NumberFormat(document.documentElement.lang === "ar" ? "ar-JO" : "en");
  const arabic = () => document.documentElement.lang === "ar";
  const name = (chapter) => chapter.querySelector("h2").textContent.trim();
  let count = Math.min(batchSize, chapters.length);

  function update() {
    chapters.forEach((chapter, index) => { chapter.hidden = index >= count; });
    const next = chapters[count];
    const heading = document.createElement("h2");
    const progress = document.createElement("p");
    const button = document.createElement("a");
    heading.textContent = next ? (arabic() ? "الحكاية لسه مكملّة" : "The story continues") :
      (arabic() ? "إلى أن نلتقي، يا أردن" : "Until we meet again, Jordan");
    progress.textContent = arabic() ? "المحطات الظاهرة " + number().format(count) + " من " + number().format(chapters.length) :
      number().format(count) + " of " + number().format(chapters.length) + " chapters revealed";
    button.className = "jordan-continue";
    button.href = next ? "#" + next.id : "#jordan-chapters-title";
    button.textContent = next
      ? (arabic() ? "كمّل الحكاية · " : "Continue the story · ") + name(next)
      : (arabic() ? "ارجع لفهرس الحكاية" : "Back to the chapter index");
    continuation.replaceChildren(heading,progress,button);
    continuation.hidden = false;
  }
  function reveal(id) {
    const index = chapters.findIndex((chapter) => chapter.id === id);
    if (index < count) return;
    count = Math.min(chapters.length, (Math.floor(index / batchSize) + 1) * batchSize);
    update();
  }
  function syncHash() {
    const id = location.hash.slice(1);
    reveal(id);
    const target = chapters.find((chapter) => chapter.id === id);
    if (target) requestAnimationFrame(() => target.scrollIntoView({block:"start"}));
  }
  document.addEventListener("click",(event) => {
    const link = event.target.closest(".jordan-index a[href^='#'], .jordan-continue");
    if (link) reveal(link.hash.slice(1));
  });
  document.addEventListener("roamly:languagechange",update);
  window.addEventListener("hashchange",syncHash);
  update();
  syncHash();
})();

(function () {
  "use strict";

  const film = document.getElementById("jordan-film");
  const toggle = document.getElementById("jordan-film-toggle");
  if (!film || !toggle) return;
  const motion = window.matchMedia("(prefers-reduced-motion: reduce)");

  function updateLabel() {
    const playing = !film.paused;
    const arabic = document.documentElement.lang === "ar";
    const play = arabic ? "شغّل فيديو الأردن" : "Play Jordan video";
    const pause = arabic ? "أوقف فيديو الأردن مؤقتاً" : "Pause Jordan video";
    toggle.textContent = playing ? pause : play;
  }

  function play() {
    film.play().catch(updateLabel);
  }

  toggle.hidden = false;
  toggle.addEventListener("click", () => {
    if (film.paused) play();
    else film.pause();
  });
  film.addEventListener("playing", updateLabel);
  film.addEventListener("pause", updateLabel);
  film.querySelector("source").addEventListener("error", () => {
    toggle.hidden = true;
  });
  motion.addEventListener("change", () => {
    if (motion.matches) film.pause();
  });
  document.addEventListener("roamly:languagechange", updateLabel);
  updateLabel();
  if (!motion.matches) play();
})();

(function () {
  "use strict";

  const route = document.querySelector(".jordan-route");
  if (!route) return;

  const arrivals = [...document.querySelectorAll(".jordan-arrival")];
  const chapters = document.querySelector(".jordan-chapters");
  const title = route.querySelector("strong");
  const line = route.querySelector(".jordan-route-copy p");
  const map = route.querySelector(".jordan-route-map");
  const mapTitle = map.querySelector("title");
  const regions = new Map([...map.querySelectorAll("[data-region]")].map((path) => [path.dataset.region, path]));
  const chapterRegions = {
    amman: "amman", salt: "balqa", jerash: "jerash", ajloun: "ajloun", irbid: "irbid", "umm-qais": "irbid",
    madaba: "madaba", "dead-sea": "balqa", karak: "karak", dana: "tafilah", petra: "maan",
    "wadi-rum": "aqaba", aqaba: "aqaba", pella: "irbid", azraq: "zarqa",
  };
  const farewell = document.getElementById("jordan-farewell-audio");
  const soundButton = document.getElementById("jordan-farewell-toggle");
  let finaleActive = false;
  let highlighted;

  function updateSoundButton() {
    if (!farewell || !soundButton) return;
    const arabic = document.documentElement.lang === "ar";
    soundButton.hidden = !finaleActive || farewell.ended || farewell.error !== null;
    soundButton.textContent = farewell.paused
      ? (arabic ? "شغّل صوت الختام" : "Play the farewell sound")
      : (arabic ? "أوقف صوت الختام مؤقتاً" : "Pause the farewell sound");
  }

  function playFarewell() {
    farewell?.play().catch(updateSoundButton);
  }

  soundButton?.addEventListener("click", () => {
    if (!finaleActive || !farewell) return;
    if (farewell.paused) playFarewell();
    else farewell.pause();
  });
  for (const event of ["playing", "pause", "ended", "error"]) {
    farewell?.addEventListener(event, updateSoundButton);
  }
  let frame = 0;

  function updateCopy() {
    const readingLine = window.innerHeight * 0.36;
    const finished = arrivals.every((element) => !element.closest(".jordan-chapter").hidden) && chapters.getBoundingClientRect().bottom <= readingLine;
    const arrival = arrivals.findLast((element) =>
      !element.closest(".jordan-chapter").hidden && element.getBoundingClientRect().top <= readingLine);
    const arabic = document.documentElement.lang === "ar";
    const label = finished
      ? (arabic ? "إلى أن نلتقي، يا أردن" : "Until we meet again, Jordan")
      : arrival
      ? arrival.querySelector("h2").textContent
      : (arabic ? "الحكاية الأردنية" : "The Jordanian Narrative");
    const sentence = finished
      ? (arabic
        ? "هون خلص الطريق، بس في أماكن بتضلّ تمشي معنا… والأردن واحد منها."
        : "The road ends here. Some places keep walking with us, and Jordan is one of them.")
      : arrival
      ? arrival.querySelector(".jordan-arrival-line").textContent
      : (arabic ? "في كل طريق بالأردن، حكاية بتستناك." : "Every road in Jordan has a story waiting for you.");
    if (title.textContent !== label) title.textContent = label;
    if (line.textContent !== sentence) line.textContent = sentence;
    const next = finished ? null : regions.get(chapterRegions[arrival?.closest(".jordan-chapter")?.id]);
    if (highlighted !== next) {
      highlighted?.classList.remove("is-current");
      next?.classList.add("is-current");
      highlighted = next;
    }
    map.classList.toggle("is-finale", finished);
    if (finished !== finaleActive) {
      finaleActive = finished;
      if (finished) playFarewell();
      else if (farewell) {
        farewell.pause();
        farewell.currentTime = 0;
      }
    }
    updateSoundButton();
    const location = next ? arrival.querySelector(".jordan-arrival-location").textContent : "";
    const mapLabel = [arabic ? "خريطة الأردن" : "Map of Jordan", location].filter(Boolean).join(" · ");
    if (mapTitle.textContent !== mapLabel) mapTitle.textContent = mapLabel;
    return Boolean(arrival) || finished;
  }

  function update() {
    frame = 0;
    // The opening video already carries the title; the map joins at the first place.
    route.hidden = !updateCopy();
    const scrollable = Math.max(1, document.documentElement.scrollHeight - window.innerHeight);
    const progress = Math.max(0, Math.min(1, window.scrollY / scrollable));
    const compact = window.innerWidth <= 760;
    const travel = compact ? 0.15 : 0.48;
    const start = compact ? 0.64 : 0.23;
    const edge = Math.max(0, window.innerHeight - route.offsetHeight - 18);
    const y = Math.min(edge, window.innerHeight * (start + progress * travel));
    route.style.setProperty("--jordan-flag-y", Math.round(y) + "px");
  }

  function schedule() {
    if (!frame) frame = window.requestAnimationFrame(update);
  }

  window.addEventListener("scroll", schedule, { passive: true });
  window.addEventListener("resize", schedule);
  window.addEventListener("pageshow", schedule);
  document.addEventListener("roamly:languagechange", schedule);
  const layout = new ResizeObserver(schedule);
  layout.observe(document.body);
  schedule();
})();

(function () {
  "use strict";

  const flag = document.querySelector(".jordan-route-flag");
  const canvas = flag?.getContext("2d");
  if (!canvas) return;

  // Paint the flag once, then bend narrow slices through a moving cloth wave.
  const cloth = document.createElement("canvas");
  cloth.width = flag.width;
  cloth.height = cloth.width / 2;
  const pattern = cloth.getContext("2d");
  const { width, height } = cloth;
  const stripe = height / 3;
  ["#111", "#fff", "#007a3d"].forEach((color, index) => {
    pattern.fillStyle = color;
    pattern.fillRect(0, index * stripe, width, stripe);
  });
  pattern.fillStyle = "#ce1126";
  pattern.beginPath();
  pattern.moveTo(0, 0);
  pattern.lineTo(width / 2, height / 2);
  pattern.lineTo(0, height);
  pattern.fill();

  pattern.fillStyle = "#fff";
  pattern.beginPath();
  for (let point = 0; point < 14; point++) {
    const angle = -Math.PI / 2 + point * Math.PI / 7;
    const radius = point % 2 ? height * .067 : height / 9;
    pattern.lineTo(width / 6 + Math.cos(angle) * radius, height / 2 + Math.sin(angle) * radius);
  }
  pattern.fill();

  const motion = window.matchMedia("(prefers-reduced-motion: reduce)");
  let frame;

  function draw(time) {
    const wind = time / 520;
    canvas.clearRect(0, 0, flag.width, flag.height);
    for (let x = 0; x < width; x += 2) {
      const distance = x / width;
      const wave = distance * 10 - wind;
      const ripple = Math.sin(wave) + .23 * Math.sin(wave * 2 - wind * .5);
      const top = 21 + distance * (6 + 14 * ripple);
      const length = height * (1 - distance * (.09 + .1 * Math.cos(wave)));
      const light = distance * (.21 * Math.cos(wave) + .07 * Math.cos(wave * 2));
      canvas.drawImage(cloth, x, 0, 2, height, x, top, 2, length);
      canvas.fillStyle = light > 0 ? "#fff" : "#17100b";
      canvas.globalAlpha = Math.abs(light);
      canvas.fillRect(x, top, 2, length);
      canvas.globalAlpha = 1;
    }
    if (!motion.matches) frame = requestAnimationFrame(draw);
  }

  function restart() {
    cancelAnimationFrame(frame);
    draw(motion.matches ? 0 : performance.now());
  }

  motion.addEventListener("change", restart);
  restart();
})();

(() => {
  const video = document.querySelector("[data-hero-video]");
  if (!video) return;
  const backdrop = document.querySelector(".jordan-feature-film__backdrop video");
  const farewell = document.getElementById("jordan-farewell-audio");
  const motion = matchMedia("(prefers-reduced-motion: reduce)");
  const frame = document.createElement("div");
  frame.className = "jordan-feature-film__video-frame";
  video.before(frame);
  frame.append(video);
  const play = document.createElement("button");
  play.type = "button";
  play.className = "jordan-feature-film__start";
  play.innerHTML = '<i class="fa-solid fa-play" aria-hidden="true"></i>';
  frame.append(play);

  function updateLabel() {
    const arabic = document.documentElement.lang === "ar";
    play.setAttribute("aria-label", arabic ? "شغّل الفيديو" : "Play the video");
    play.hidden = !video.paused;
    video.setAttribute("aria-label", arabic ? "السردية الأردنية" : "The Jordanian Narrative");
  }

  function syncBackdrop() {
    if (video.paused || motion.matches) {
      backdrop.pause();
      return;
    }
    if (Math.abs(video.currentTime - backdrop.currentTime) > 0.3) backdrop.currentTime = video.currentTime;
    if (backdrop.paused) backdrop.play().catch(() => {});
  }

  play.addEventListener("click", () => video.play().catch(() => video.focus()));
  video.addEventListener("play", () => {
    farewell?.pause();
    updateLabel();
  });
  video.addEventListener("pause", () => {
    updateLabel();
    syncBackdrop();
  });
  video.addEventListener("waiting", () => backdrop.pause());
  video.addEventListener("playing", syncBackdrop);
  video.addEventListener("seeked", syncBackdrop);
  backdrop.addEventListener("loadedmetadata", syncBackdrop);
  farewell?.addEventListener("playing", () => video.pause());
  motion.addEventListener("change", syncBackdrop);
  document.addEventListener("roamly:languagechange", updateLabel);
  updateLabel();
})();