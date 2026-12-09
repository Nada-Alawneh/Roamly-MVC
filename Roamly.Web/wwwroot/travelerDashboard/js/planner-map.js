(function () {
  "use strict";

  const card = document.querySelector(".planner-live-map");
  if (!card) return;

  const frame = card.querySelector("[data-live-map]");
  const controls = card.querySelector("[data-map-stops]");
  const count = card.querySelector("[data-map-count]");
  const status = card.querySelector("[data-map-status]");
  const external = card.querySelector("[data-map-external]");
  const tr = (en, ar) => document.documentElement.lang === "ar" ? ar : en;
  const cityCache = new Map();
  let map, layer;
  let visits = [];
  let selected = -1;
  let routeKey = "";
  let request = 0;
  let tilesReady = false;
  let tilesFailed = false;

  function geocode(destination) {
    const key = destination.trim().toLowerCase();
    if (/^(istanbul|إسطنبول|اسطنبول)(,\s*(turkey|türkiye|تركيا))?$/i.test(key)) {
      return Promise.resolve({ point: [41.01384, 28.94966], zoom: 12 });
    }
    const language = /[\u0600-\u06ff]/.test(destination) ? "ar" : "en";
    const cacheKey = language + ":" + key;
    if (!cityCache.has(cacheKey)) {
      const [city, country] = destination.split(",").map((part) => part.trim());
      const query = new URLSearchParams({ name: city, language, count: "20" });
      if (/^(turkey|türkiye|تركيا)$/i.test(country || "")) {
        query.set("name", /^cappadocia$/i.test(city) ? "Göreme" : city);
        query.set("countryCode", "TR");
      }
      const lookup = fetch("https://geocoding-api.open-meteo.com/v1/search?" + query, {
        signal: AbortSignal.timeout(7000),
      }).then(async (reply) => {
        if (!reply.ok) throw Error("Location lookup failed");
        const name = query.get("name").split(",")[0].trim().toLowerCase();
        const places = (await reply.json()).results || [];
        const wantedCountry = country?.toLowerCase();
        const exact = places.find((place) => place.name?.toLowerCase() === name &&
          (!wantedCountry || query.has("countryCode") ||
            [place.country?.toLowerCase(), place.country_code?.toLowerCase()].includes(wantedCountry)));
        if (!exact || !Number.isFinite(exact.latitude) || !Number.isFinite(exact.longitude)) return null;
        return { point: [exact.latitude, exact.longitude], zoom: exact.feature_code === "PCLI" ? 7 :
          exact.feature_code === "ISL" || /^ADM/.test(exact.feature_code) ? 9 : 12 };
      }).catch(() => {
        cityCache.delete(cacheKey);
        return null;
      });
      cityCache.set(cacheKey, lookup);
    }
    return cityCache.get(cacheKey);
  }

  function initMap() {
    if (map || !window.L) return;
    map = L.map(frame, { scrollWheelZoom: false, worldCopyJump: true, zoomControl: false }).setView([20, 0], 2);
    L.control.zoom({ position: "topright" }).addTo(map);
    const tiles = L.tileLayer("https://tile.openstreetmap.org/{z}/{x}/{y}.png", {
      maxZoom: 19,
      attribution: '© <a href="https://www.openstreetmap.org/copyright">OpenStreetMap</a>',
    }).addTo(map);
    tiles.on("tileload", () => {
      if (!tilesReady) {
        tilesReady = true;
        showStatus();
      }
    });
    tiles.on("tileerror", () => {
      tilesFailed = true;
      if (!tilesReady) showStatus();
    });
    layer = L.layerGroup().addTo(map);
    new ResizeObserver(() => map.invalidateSize({ pan: false })).observe(frame);
  }

  function showStatus() {
    const current = visits[selected];
    const located = visits.filter(({ location }) => location).length;
    if (!window.L || (tilesFailed && !tilesReady)) {
      status.textContent = tr("Map imagery is unavailable. You can still open the destination in Google Maps.",
        "صور الخريطة غير متاحة حاليًا. بتقدري تفتحي الوجهة على خرائط Google.");
    } else if (visits.some(({ location }) => location === undefined)) {
      status.textContent = tr("Finding your stops…", "عم نحدّد محطّات الرحلة…");
    } else if (current && !current.location) {
      status.textContent = tr("We couldn’t locate this stop. Try adding its city and country.",
        "ما قدرنا نحدّد هالمحطّة. جرّبي كتابة اسم المدينة والبلد.");
    } else if (located < visits.length) {
      status.textContent = tr("Some stops could not be located. Select a stop to open it in Google Maps.",
        "في محطّات ما قدرنا نحدّدها. اختاري أي محطّة لفتحها على خرائط Google.");
    } else {
      status.textContent = tr("Pins show destination areas. Dashed lines connect the stops in trip order.",
        "العلامات بتحدّد مناطق الوجهات، والخط المتقطّع بيربط المحطّات حسب ترتيب الرحلة.");
    }
  }

  function dayRange(visit) {
    const prefix = visit.first === visit.last ? tr("Day", "اليوم") : tr("Days", "الأيام");
    return prefix + " " + (visit.first === visit.last ? visit.first : visit.first + "–" + visit.last);
  }

  function renderControls() {
    count.textContent = visits.length + " " + (visits.length === 1 ? tr("stop", "محطّة") : tr("stops", "محطّات"));
    const options = [[-1, tr("Whole route", "المسار كامل")], ...visits.map((visit, index) =>
      [index, (index + 1) + " · " + visit.destination])];
    const focused = controls.contains(document.activeElement) ? document.activeElement.dataset.mapStop : undefined;
    controls.replaceChildren(...options.map(([index, name]) => {
      const button = document.createElement("button");
      button.type = "button";
      button.dataset.mapStop = index;
      button.textContent = name;
      button.setAttribute("aria-pressed", String(index === selected));
      return button;
    }));
    if (focused !== undefined) controls.querySelector('[data-map-stop="' + focused + '"]')?.focus({ preventScroll: true });
    const query = visits[selected]?.destination || visits[0]?.destination || "";
    external.href = "https://www.google.com/maps/search/?api=1&query=" + encodeURIComponent(query);
  }

  function popupFor(visit) {
    const popup = document.createElement("div");
    const title = document.createElement("strong");
    title.textContent = visit.destination;
    const range = document.createElement("p");
    range.textContent = dayRange(visit);
    const experiences = document.createElement("ul");
    for (let day = visit.first; day <= visit.last; day++) {
      const items = document.getElementById("planner-day-" + day)?.querySelectorAll("[data-day-experience-name]") || [];
      for (const item of items) {
        const entry = document.createElement("li");
        entry.textContent = item.textContent;
        experiences.append(entry);
      }
    }
    const link = document.createElement("a");
    link.href = "#planner-day-" + visit.first;
    link.textContent = tr("See this stop in the itinerary", "شوف هالمحطّة بالبرنامج");
    link.addEventListener("click", () => {
      const day = document.getElementById("planner-day-" + visit.first);
      if (day) day.open = true;
    });
    popup.append(title, range);
    if (experiences.children.length) popup.append(experiences);
    popup.append(link);
    return popup;
  }

  function renderMap(move = false) {
    renderControls();
    showStatus();
    if (!map) return;
    map.stop();
    layer.clearLayers();
    const located = visits.filter(({ location }) => location);
    let selectedMarker;
    for (let i = 1; i < visits.length; i++) {
      const from = visits[i - 1].location;
      const to = visits[i].location;
      if (from && to) {
        L.polyline([from.point, to.point], {
          color: "#a76113", weight: 3, dashArray: "6 8", opacity: .85, interactive: false,
        }).addTo(layer);
      }
    }
    visits.forEach((visit, index) => {
      if (!visit.location) return;
      const marker = L.marker(visit.location.point, {
        icon: L.divIcon({
          className: "planner-map-pin" + (index === selected ? " is-active" : ""),
          html: String(index + 1), iconSize: [34, 34], iconAnchor: [17, 17], popupAnchor: [0, -16],
        }),
        title: visit.destination,
        alt: visit.destination,
      }).bindPopup(popupFor(visit)).addTo(layer);
      marker.on("click", () => selectStop(index));
      if (index === selected) selectedMarker = marker;
    });
    if (!move || !located.length) return;
    const motion = !window.matchMedia("(prefers-reduced-motion: reduce)").matches;
    map.invalidateSize({ pan: false });
    const focus = visits[selected]?.location || (located.length === 1 ? located[0].location : null);
    if (!focus) {
      map.fitBounds(located.map(({ location }) => location.point), { padding: [42, 42], maxZoom: 11, animate: motion });
      return;
    }
    if (motion && (map.getZoom() !== focus.zoom || map.distance(map.getCenter(), focus.point) > 20)) {
      map.once("moveend", () => {
        if (selectedMarker && layer.hasLayer(selectedMarker)) selectedMarker.openPopup();
      });
      map.flyTo(focus.point, focus.zoom, { duration: .65 });
    } else {
      map.setView(focus.point, focus.zoom, { animate: false });
      selectedMarker?.openPopup();
    }
  }

  function selectStop(index) {
    selected = index;
    renderMap(true);
  }

  controls.addEventListener("click", (event) => {
    const button = event.target.closest("[data-map-stop]");
    if (button) selectStop(Number(button.dataset.mapStop));
  });
  async function loadRoute(trip) {
    const stops = trip.stops?.length ? trip.stops : [{ destination: trip.destination, days: trip.days }];
    const key = JSON.stringify(stops);
    if (key === routeKey) {
      renderControls();
      showStatus();
      return;
    }
    routeKey = key;
    const revision = ++request;
    let first = 1;
    visits = stops.map((stop) => {
      const visit = { destination: stop.destination, first, last: first + stop.days - 1 };
      first += stop.days;
      return visit;
    });
    selected = -1;
    initMap();
    renderMap();
    if (!map) return;
    const results = await Promise.all(visits.map(({ destination }) => geocode(destination)));
    if (revision !== request) return;
    visits.forEach((visit, index) => { visit.location = results[index]; });
    renderMap(true);
  }
  window.addEventListener("roamly:routemapupdate", (event) => loadRoute(event.detail));

  const weather = document.querySelector("[data-trip-weather]");
  const weatherStop = weather.querySelector("[data-weather-stop]");
  const weatherStatus = weather.querySelector("[data-weather-status]");
  const weatherDays = weather.querySelector("[data-weather-days]");
  let weatherTrip;
  let weatherRevision = 0;
  let weatherKey = "";
  async function forecast() {
    if (!weather.open || !weatherTrip) return;
    const revision = ++weatherRevision;
    const visit = visits[Number(weatherStop.value)];
    if (!visit) return;
    weatherDays.replaceChildren();
    weatherStatus.textContent = tr("Checking your travel dates…", "عم نتحقّق من طقس تواريخ رحلتك…");
    const travelDate = (day) => {
      const date = new Date(weatherTrip.date + "T12:00:00Z");
      date.setUTCDate(date.getUTCDate() + day - 1);
      return date.toISOString().slice(0, 10);
    };
    const today = new Date();
    const limit = new Date(today);
    limit.setUTCDate(limit.getUTCDate() + 15);
    if (travelDate(visit.first) > limit.toISOString().slice(0, 10)) {
      weatherStatus.textContent = tr("Check closer to your trip for a forecast.", "ارجعي شيّكي قبل الرحلة بوقت أقرب عشان يطلع التوقّع.");
      return;
    }
    try {
      const location = await geocode(visit.destination);
      if (!location) throw Error("Location unavailable");
      const [latitude, longitude] = location.point;
      const query = new URLSearchParams({ latitude, longitude, timezone: "auto", forecast_days: "16",
        daily: "temperature_2m_min,temperature_2m_max,precipitation_probability_max" });
      const reply = await fetch("https://api.open-meteo.com/v1/forecast?" + query, { signal: AbortSignal.timeout(7000) });
      if (!reply.ok) throw Error("Forecast unavailable");
      const { daily } = await reply.json();
      if (revision !== weatherRevision) return;
      const dateFormat = new Intl.DateTimeFormat(tr("en", "ar-JO"), { weekday: "short", day: "numeric", month: "short", timeZone: "UTC" });
      daily.time.forEach((date, index) => {
        if (date < travelDate(visit.first) || date > travelDate(visit.last)) return;
        const values = [daily.temperature_2m_min[index], daily.temperature_2m_max[index], daily.precipitation_probability_max[index]];
        if (!values.every(Number.isFinite)) return;
        const row = document.createElement("li");
        row.textContent = dateFormat.format(new Date(date + "T12:00:00Z")) + " · " +
          values[0] + "–" + values[1] + " °C · " + tr("Rain chance ", "احتمال المطر ") + values[2] + "%";
        weatherDays.append(row);
      });
      weatherStatus.textContent = weatherDays.childElementCount ? "" :
        tr("No forecast is available for these travel dates.", "ما في توقّعات لتواريخ السفر هاي حاليًا.");
    } catch {
      if (revision === weatherRevision) weatherStatus.textContent =
        tr("The forecast is unavailable right now. Try again later.", "التوقّعات مش متاحة هلأ. جرّبي مرة ثانية لاحقًا.");
    }
  }
  weather.addEventListener("toggle", forecast);
  weatherStop.addEventListener("change", forecast);
  window.addEventListener("roamly:routemapupdate", ({ detail }) => {
    weatherTrip = detail;
    const key = JSON.stringify([detail.date, routeKey]);
    if (key === weatherKey) return;
    weatherKey = key;
    weatherStop.replaceChildren(...visits.map((visit, index) => new Option(visit.destination, index)));
    forecast();
  });
})();
