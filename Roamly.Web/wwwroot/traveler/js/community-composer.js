// The writing box: a preview of the chosen file, a YouTube link, and one mention. Without this script the same fields stay open.
(() => {
  const form = document.querySelector("[data-composer]");
  if (!form) return;
  const say = (ar, en) => document.documentElement.lang === "ar" ? ar : en;
  const story = form.elements.body;
  const file = form.elements.attachment;
  const link = form.elements.videoUrl;
  const chosen = form.querySelector("[data-composer-chosen]");
  const error = form.querySelector("[data-composer-error]");
  const search = form.querySelector("[data-mention-search]");
  const people = [...form.querySelectorAll(".mention-choice")];
  const panels = [...form.querySelectorAll("[data-composer-panel]")];
  const youtube = /^https:\/\/(youtu\.be\/|(www\.|m\.)?youtube\.com\/(shorts\/|watch\?(.*&)?v=))[\w-]{11}(?![\w-])/;
  let preview = "";
  let problem = null;

  form.classList.add("is-ready");
  search.hidden = people.length < 6;
  form.querySelectorAll("[data-composer-open]").forEach(button => {
    button.hidden = false;
    button.addEventListener("click", () => open(button.getAttribute("aria-expanded") === "true" ? null : button.dataset.composerOpen, true));
  });
  open(null);

  function open(name, focus) {
    for (const panel of panels) panel.hidden = panel.dataset.composerPanel !== name;
    form.querySelectorAll("[data-composer-open]").forEach(button => button.setAttribute("aria-expanded", String(button.dataset.composerOpen === name)));
    if (focus && name === "link") link.focus();
    if (focus && name === "mention") (search.hidden ? people[0]?.querySelector("input") : search)?.focus();
  }

  function warn(ar, en) {
    problem = ar ? [ar, en] : null;
    error.hidden = !problem;
    error.textContent = problem ? say(ar, en) : "";
  }

  function chip(text, media, remove) {
    const item = document.createElement("span");
    item.className = "composer-chip";
    item.setAttribute("data-user-content", "");
    if (media) item.append(media);
    const name = document.createElement("span");
    name.textContent = text;
    const button = document.createElement("button");
    button.type = "button";
    button.setAttribute("aria-label", say("إزالة ", "Remove ") + text);
    button.innerHTML = '<i class="fa-solid fa-xmark" aria-hidden="true"></i>';
    button.addEventListener("click", () => { remove(); show(); story.focus(); });
    item.append(name, button);
    chosen.append(item);
  }

  function show() {
    chosen.replaceChildren();
    const picked = file.files[0];
    if (picked) {
      const media = document.createElement(picked.type.startsWith("video/") ? "video" : "img");
      if (media.tagName === "VIDEO") media.muted = true; else media.alt = "";
      media.src = preview;
      chip(picked.name, media, () => { file.value = ""; });
    }
    if (link.value.trim() && youtube.test(link.value.trim())) chip(say("فيديو يوتيوب", "YouTube video"), null, () => { link.value = ""; });
    const person = people.find(row => row.querySelector("input").checked);
    if (person) chip("@" + person.querySelector("strong").textContent.trim(), null, () => { person.querySelector("input").checked = false; });
    chosen.hidden = !chosen.childElementCount;
  }

  function filter(text) {
    const wanted = text.trim().toLowerCase();
    let shown = 0;
    for (const row of people) {
      row.hidden = !(row.dataset.mentionName + " " + row.querySelector("strong").textContent).toLowerCase().includes(wanted);
      if (!row.hidden) shown++;
    }
    form.querySelector("[data-mention-none]").hidden = shown > 0;
  }

  file.addEventListener("change", () => {
    warn();
    URL.revokeObjectURL(preview);
    const picked = file.files[0];
    if (picked && picked.size > 20000000) {
      file.value = "";
      warn("اختار صورة أو فيديو أقل من ٢٠ ميغابايت.", "Choose a photo or video under 20 MB.");
    } else if (picked && !file.accept.split(",").includes(picked.type)) {
      file.value = "";
      warn("اختار ملف صورة أو فيديو بصيغة مدعومة.", "Choose a supported image or video.");
    } else if (picked) preview = URL.createObjectURL(picked);
    show();
  });
  link.addEventListener("change", () => {
    if (link.value.trim() && !youtube.test(link.value.trim())) warn("استخدم رابط يوتيوب صالح.", "Use a valid YouTube video link.");
    else { warn(); if (link.value.trim()) open(null); }
    show();
  });
  search.addEventListener("input", () => filter(search.value));
  // Typing @ in the story opens the same list and filters it.
  story.addEventListener("input", () => {
    const typed = story.value.slice(0, story.selectionStart).match(/(?:^|\s)@([^@\n]{0,30})$/);
    if (typed) { filter(typed[1]); if (people.some(row => !row.hidden)) open("mention"); }
  });
  for (const row of people) {
    const radio = row.querySelector("input");
    radio.addEventListener("change", () => {
      const end = story.selectionStart;
      const before = story.value.slice(0, end).replace(/(^|\s)@[^@\n]{0,30}$/, "$1");
      story.value = before + story.value.slice(end);
      filter(search.value = "");
      show();
    });
    row.addEventListener("click", event => { if (event.target !== radio) setTimeout(() => open(null)); });
  }
  form.addEventListener("submit", event => {
    if (link.value.trim() && !youtube.test(link.value.trim())) {
      event.preventDefault();
      open("link", true);
      warn("استخدم رابط يوتيوب صالح.", "Use a valid YouTube video link.");
      return;
    }
    form.querySelector('[type="submit"]').disabled = true;
  });
  addEventListener("pageshow", () => { form.querySelector('[type="submit"]').disabled = false; show(); });
  document.addEventListener("roamly:languagechange", () => { if (problem) warn(...problem); show(); });
})();
