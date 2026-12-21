(() => {
  const panel = document.querySelector("[data-updates-url]");
  if (!panel) return;

  let signature = null;
  const summarize = (container) => JSON.stringify([
    container.querySelector("[data-request-status]")?.dataset.requestStatus,
    [...container.querySelectorAll(".account-workspace__request-details dd")].map(node => node.textContent),
    [...container.querySelectorAll(".hosting-message p, .account-workspace__card > p [data-user-content]")]
      .map((node) => node.textContent)
  ]);
  signature = summarize(panel);

  async function refresh() {
    if (document.hidden) return;
    try {
      const result = await fetch(panel.dataset.updatesUrl, { redirect: "error", cache: "no-store" });
      if (!result.ok) return;
      const next = new DOMParser().parseFromString(await result.text(), "text/html").body;
      const nextSignature = summarize(next);
      if (nextSignature === signature) return;
      signature = nextSignature;
      panel.replaceChildren(...next.childNodes);
      if (panel.querySelector("[data-request-status]")?.dataset.requestStatus !== "Pending")
        document.getElementById("hosting-decision")?.remove();
    } catch {
      // The rendered conversation and message form remain available while offline.
    }
  }
  setInterval(refresh, 10000);
  document.addEventListener("visibilitychange", refresh);
})();
