// Pricing: one account's prices at a time. The address keeps the choice, so /pricing#agency-plans opens on it.
(() => {
  const nav = document.querySelector("[data-pricing-audiences]");
  if (!nav) return;
  const links = [...nav.querySelectorAll("a")];
  const chosen = () => links.find((link) => link.hash === location.hash);

  const show = () => {
    const active = chosen() || links[0];
    for (const link of links) {
      document.querySelector(link.hash).hidden = link !== active;
      if (link === active) link.setAttribute("aria-current", "true");
      else link.removeAttribute("aria-current");
    }
  };
  const showFromAddress = () => {
    show();
    if (chosen()) nav.scrollIntoView({ behavior: "instant" });
  };

  nav.addEventListener("click", (event) => {
    const link = event.target.closest("a");
    if (!link || event.ctrlKey || event.metaKey || event.shiftKey || event.altKey) return;
    event.preventDefault();
    if (location.hash !== link.hash) history.pushState(null, "", link.hash);
    show();
  });
  window.addEventListener("hashchange", showFromAddress);
  window.addEventListener("popstate", show);
  window.addEventListener("load", () => requestAnimationFrame(showFromAddress));
  show();
})();
