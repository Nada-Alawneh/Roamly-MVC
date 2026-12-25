(() => {
  const cards = [...document.querySelectorAll("[data-community-reel]")];
  if (!cards.length) return;

  const videos = cards.map(card => card.querySelector("video"));
  const observer = new IntersectionObserver(entries => {
    for (const entry of entries) {
      if (!entry.isIntersecting) entry.target.pause();
    }
  }, { threshold: 0 });

  cards.forEach((card, index) => {
    const video = videos[index];
    const cover = card.querySelector(".community-reel__cover");
    const button = card.querySelector(".community-reel__play");
    // A video without a cover fills the space around it with its own first picture.
    if (!cover) {
      const paint = () => {
        if (!video.videoWidth || card.querySelector("canvas")) return;
        const back = document.createElement("canvas");
        back.className = "community-frame__blur";
        back.width = 96;
        back.height = Math.round(96 * video.videoHeight / video.videoWidth);
        back.getContext("2d").drawImage(video, 0, 0, back.width, back.height);
        card.prepend(back);
      };
      if (video.requestVideoFrameCallback) video.requestVideoFrameCallback(paint);
      else if (video.readyState > 1) paint();
      else video.addEventListener("loadeddata", paint, { once: true });
    }

    function update() {
      if (!button) return;
      if (cover) cover.hidden = !video.paused;
      button.hidden = !video.paused;
      const ar = document.documentElement.lang === "ar";
      button.setAttribute("aria-label", video.currentTime > 0 && !video.ended
        ? (ar ? "كمّل الريل" : "Resume reel")
        : (ar ? "شغّل الريل" : "Play reel"));
    }

    button?.addEventListener("click", () => {
      video.play().then(() => video.focus()).catch(() => video.focus());
    });
    video.addEventListener("play", () => {
      videos.filter(other => other !== video).forEach(other => other.pause());
      update();
    });
    video.addEventListener("pause", update);
    video.addEventListener("ended", update);
    document.addEventListener("roamly:languagechange", update);
    if (button) {
      video.controls = false;
      video.addEventListener("play", () => { video.controls = true; }, { once: true });
    }
    observer.observe(video);
    update();
  });
})();
(() => {
  const arabic = () => document.documentElement.lang === "ar";
  for (const post of document.querySelectorAll(".community-post")) {
    const slides = [...post.querySelectorAll("[data-reel-slide]")];
    if (slides.length < 2) continue;
    const gallery = document.createElement("div");
    gallery.className = "community-carousel";
    slides[0].before(gallery);
    gallery.append(...slides);
    const nav = document.createElement("div");
    nav.className = "community-carousel__nav";
    nav.innerHTML = '<button type="button" data-prev></button><span role="status"></span><button type="button" data-next></button>';
    gallery.append(nav);
    const [prev, next] = nav.querySelectorAll("button");
    const status = nav.querySelector("span");
    let active = 0;

    function update() {
      const rtl = document.documentElement.dir === "rtl";
      prev.textContent = rtl ? "›" : "‹";
      next.textContent = rtl ? "‹" : "›";
      prev.setAttribute("aria-label", arabic() ? "السابق" : "Previous");
      next.setAttribute("aria-label", arabic() ? "التالي" : "Next");
      const number = new Intl.NumberFormat(arabic() ? "ar-JO" : "en");
      status.textContent = number.format(active + 1) + " / " + number.format(slides.length);
      slides.forEach((slide, index) => { slide.hidden = index !== active; });
    }

    function move(step) {
      const old = slides[active];
      old.querySelector("video")?.pause();
      const previousEmbed = old.querySelector("iframe");
      if (previousEmbed?.hasAttribute("src")) {
        previousEmbed.dataset.reelSrc = previousEmbed.getAttribute("src");
        previousEmbed.removeAttribute("src");
      }
      active = (active + step + slides.length) % slides.length;
      const embed = slides[active].querySelector("iframe[data-reel-src]");
      if (embed) embed.src = embed.dataset.reelSrc;
      update();
    }

    prev.addEventListener("click", () => move(-1));
    next.addEventListener("click", () => move(1));
    document.addEventListener("roamly:languagechange", update);
    update();
  }

  // A long story folds to four lines with one button to open it.
  for (const text of document.querySelectorAll(".community-post__text")) {
    text.classList.add("is-short");
    if (text.scrollHeight <= text.clientHeight + 4) { text.classList.remove("is-short"); continue; }
    const more = document.createElement("button");
    more.type = "button";
    more.className = "community-post__more";
    const label = () => {
      const short = text.classList.contains("is-short");
      more.textContent = short ? (arabic() ? "اقرأ أكثر" : "Read more") : (arabic() ? "اقرأ أقل" : "Read less");
      more.setAttribute("aria-expanded", String(!short));
    };
    more.setAttribute("data-user-content", "");
    more.addEventListener("click", () => { text.classList.toggle("is-short"); label(); });
    document.addEventListener("roamly:languagechange", label);
    text.after(more);
    label();
  }

  const viewer = document.querySelector("[data-photo-dialog]");
  if (viewer) {
    for (const link of document.querySelectorAll("[data-photo]")) {
      link.addEventListener("click", event => {
        if (event.ctrlKey || event.metaKey || event.shiftKey) return;
        event.preventDefault();
        viewer.querySelector("img").src = link.href;
        viewer.showModal();
      });
    }
    viewer.addEventListener("click", event => {
      if (event.target === viewer || event.target.closest("[data-photo-close]")) viewer.close();
    });
  }

  for (const form of document.querySelectorAll("[data-community-like]")) {
    const button = form.querySelector("button");
    const icon = form.querySelector("[data-heart-icon]");
    const count = form.querySelector("[data-heart-count]");
    const status = form.querySelector("[data-heart-status]");
    let pending = false;

    function updateLabel() {
      const liked = button.getAttribute("aria-pressed") === "true";
      button.setAttribute("aria-label", liked
        ? (arabic() ? "إلغاء الإعجاب" : "Unlike")
        : (arabic() ? "إعجاب" : "Like"));
    }

    form.addEventListener("submit", async event => {
      event.preventDefault();
      if (pending) return;
      pending = true;
      const data = new FormData(form);
      data.set(button.name, button.value);
      try {
        const response = await fetch(form.action, { method:"POST", body:data, headers:{ Accept:"application/json" } });
        if (!response.ok) throw new Error("Like not saved");
        const result = await response.json();
        button.setAttribute("aria-pressed", String(result.liked));
        button.value = String(!result.liked);
        icon.textContent = result.liked ? "♥" : "♡";
        count.textContent = result.count;
        status.textContent = "";
        updateLabel();
      } catch {
        status.textContent = arabic() ? "تعذّر حفظ الإعجاب. جرّب مرة ثانية." : "Could not save your reaction. Try again.";
      } finally {
        pending = false;
      }
    });
    document.addEventListener("roamly:languagechange", updateLabel);
    updateLabel();
  }
})();