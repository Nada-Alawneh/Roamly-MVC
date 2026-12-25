// Messages page: send without reloading, show new messages as they arrive, search by name, and confirm before deleting.
(() => {
  const root = document.querySelector("[data-messenger]");
  if (!root) return;
  const log = root.querySelector("[data-messenger-log]");
  const list = root.querySelector("[data-messenger-list]");
  const compose = root.querySelector("[data-messenger-compose]");
  const search = root.querySelector("[data-messenger-search]");
  const toEnd = () => { if (log) log.scrollTop = log.scrollHeight; };
  // The page is compared as the server wrote it, so translating it on screen never looks like a change.
  const source = { log: null, list: null };

  function filter() {
    const wanted = (search?.value || "").trim().toLowerCase();
    list.querySelectorAll("[data-name]").forEach(row => { row.hidden = !row.dataset.name.toLowerCase().includes(wanted); });
  }
  function show(html, sent) {
    const next = new DOMParser().parseFromString(html, "text/html").querySelector("[data-messenger]");
    if (!next || next.dataset.chat !== root.dataset.chat) return false;
    for (const [key, node] of [["log", log], ["list", list]]) {
      const fresh = next.querySelector(`[data-messenger-${key}]`);
      if (!node || !fresh || source[key] === fresh.innerHTML) continue;
      const first = source[key] === null && !sent;
      source[key] = fresh.innerHTML;
      if (first) continue;
      const atEnd = node.scrollHeight - node.scrollTop - node.clientHeight < 120;
      node.innerHTML = fresh.innerHTML;
      if (key === "log" && (sent || atEnd)) requestAnimationFrame(toEnd);
    }
    filter();
    return true;
  }
  async function refresh() {
    if (document.hidden) return;
    try {
      const reply = await fetch(location.href, { cache: "no-store" });
      if (reply.ok) show(await reply.text(), false);
    } catch { /* The page stays readable while offline. */ }
  }

  toEnd();
  refresh();
  setInterval(refresh, 7000);
  document.addEventListener("visibilitychange", refresh);
  search?.addEventListener("input", filter);

  if (compose) {
    const box = compose.elements.body, button = compose.querySelector("button");
    const grow = () => { box.style.height = "auto"; box.style.height = `${box.scrollHeight + 3}px`; };
    box.addEventListener("input", grow);
    box.addEventListener("keydown", event => {
      if (event.key !== "Enter" || event.shiftKey || event.isComposing) return;
      event.preventDefault();
      if (box.value.trim()) compose.requestSubmit();
    });
    compose.addEventListener("submit", async event => {
      if (!root.dataset.chat) return; // The first message opens its own chat page.
      event.preventDefault();
      if (!box.value.trim() || button.disabled) return;
      button.disabled = true;
      try {
        const reply = await fetch(compose.action, { method: "POST", body: new FormData(compose) });
        if (!reply.ok || !show(await reply.text(), true)) throw new Error();
        box.value = "";
        grow();
      } catch { HTMLFormElement.prototype.submit.call(compose); }
      finally { button.disabled = false; box.focus(); }
    });
  }

  const confirm = root.querySelector("[data-messenger-confirm]");
  root.querySelector("[data-messenger-delete]")?.addEventListener("click", () => confirm.showModal());
  root.querySelector("[data-messenger-keep]")?.addEventListener("click", () => confirm.close());
})();
