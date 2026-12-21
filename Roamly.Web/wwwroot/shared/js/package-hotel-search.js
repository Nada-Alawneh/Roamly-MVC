for (const form of document.querySelectorAll("[data-package-day]")) {
  const place = form.querySelector("[data-hotel-place]");
  const link = form.querySelector("[data-hotel-search]");
  if (!place || !link) continue;
  place.addEventListener("change", () => {
    const area = place.selectedOptions[0]?.dataset.place;
    if (!area) return;
    const search = new URL("https://www.google.com/maps/search/");
    search.searchParams.set("api", "1");
    search.searchParams.set("query", "Hotels in " + area + ", Jordan");
    link.href = search.href;
  });
}
