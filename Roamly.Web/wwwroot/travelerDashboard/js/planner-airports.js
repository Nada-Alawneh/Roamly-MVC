(function () {
  "use strict";

  const tr = (en, ar) => document.documentElement.lang === "ar" ? ar : en;
  const normalize = (value) => value.trim().toLowerCase().normalize("NFKD").replace(/\p{M}/gu, "");
  const fields = ["departureAirport", "arrivalAirport", "returnAirport"];
  const rentalAirports = { IST: "tr", SAW: "tr", AYT: "tr", AMM: "jo" };
  const preferredAirports = { amman: "AMM", istanbul: "IST", antalya: "AYT" };
  const cityAliases = { bali: "denpasar", cappadocia: "nevsehir", "إسطنبول": "istanbul", "اسطنبول": "istanbul",
    "أنطاليا": "antalya", "عمّان": "amman", "عمان": "amman" };

  function searchLink(from, to, date, adults, childAges, cabin, sort, returnDate) {
    const fromId = from.code + ".AIRPORT";
    const toId = to.code + ".AIRPORT";
    const url = new URL("https://www.booking.com/flights/index.html");
    const cabins = { Economy: "ECONOMY", "Premium economy": "PREMIUM_ECONOMY", Business: "BUSINESS", First: "FIRST" };
    url.search = new URLSearchParams({
      keep_landing: "1", type: returnDate ? "ROUNDTRIP" : "ONEWAY",
      from: fromId, to: toId, fromCountry: from.country, toCountry: to.country,
      fromLocationName: from.name, toLocationName: to.name, depart: date, adults,
      ...(childAges.length ? { children: childAges.join(",") } : {}),
      cabinClass: cabins[cabin] || "ECONOMY", sort, locale: "en-us",
      ...(returnDate ? { return: returnDate } : {}),
    });
    return url.href;
  }

  function mount(form, getStops) {
    const host = form.querySelector("[data-flight-search]");
    const names = new Map([["turkey", "TR"], ["usa", "US"], ["uk", "GB"], ["uae", "AE"]]);
    const displayNames = ["en", "ar"].map((lang) => new Intl.DisplayNames(lang, { type: "region", fallback: "none" }));
    const selected = {};
    let catalog = {};
    let state = "loading";
    let lastKey = "";
    const currentPlaces = () => {
      const stops = getStops();
      return [form.elements.origin.value, stops[0].destination, stops.at(-1).destination];
    };

    function placeDetails(place) {
      const parts = place.split(/[,،]/).map(normalize);
      const city = cityAliases[parts[0]] || parts[0];
      let country = names.get(parts.at(-1));
      if (!country && parts.length === 1 && city) {
        const matches = Object.keys(catalog).filter((iso) => catalog[iso].some((record) => normalize(record[2]) === city));
        if (matches.length === 1) country = matches[0];
      }
      return { city, country };
    }

    function setAirports(name, place, fallback) {
      const field = form.elements[name];
      const { city, country } = placeDetails(place);
      const airports = catalog[country] || [];
      const nearby = airports.filter((airport) => airport.slice(1).some((part) => normalize(part).includes(city)));
      const options = nearby.concat(airports.filter((airport) => !nearby.includes(airport)));
      if (selected[name] && selected[name].place !== normalize(place)) delete selected[name];
      const selection = options.find(([code]) => code === selected[name]?.code) ||
        options.find(([code]) => code === fallback) || nearby.find(([code]) => code === preferredAirports[city]) || nearby[0];
      field.replaceChildren(new Option(options.length ? tr("Choose an airport", "اختاري مطار") :
        state === "loading" ? tr("Loading airports…", "عم نحمّل المطارات…") : tr("Choose a city and country with listed airports", "اختاري مدينة ودولة إلها مطارات بالقائمة"), ""),
        ...options.map(([code, name]) => new Option(code + " · " + name, code)));
      field.disabled = !options.length;
      field.value = selection?.[0] || "";
      field.dataset.country = country || "";
    }

    function render() {
      const [origin, destination, lastStop] = currentPlaces();
      const stopNames = getStops().map((stop) => stop.destination).filter(Boolean);
      const start = form.elements.travelDate.value;
      const travelers = form.elements.travelers.value;
      const childFields = [...form.querySelectorAll("[data-flight-child-ages] select")];
      const childAges = childFields.map((field) => field.value);
      const infants = Number(form.elements.flightInfants.value);
      const cabin = form.elements.flightCabin.value;
      const days = parseInt(form.elements.duration.value, 10);
      const sort = form.elements.budget.value === "Budget" ? "CHEAPEST" : "BEST";
      const key = JSON.stringify([state, origin, stopNames, start, days, travelers, childAges, infants, cabin, sort, selected, document.documentElement.lang]);
      if (key === lastKey) return;
      lastKey = key;
      setAirports("departureAirport", origin);
      setAirports("arrivalAirport", destination);
      setAirports("returnAirport", lastStop, lastStop === destination ? form.elements.arrivalAirport.value : "");
      const [from, to, back] = fields.map((name) => {
        const field = form.elements[name];
        const row = catalog[field.dataset.country]?.find(([code]) => code === field.value);
        return row && { code: row[0], name: row[1], country: field.dataset.country };
      });
      const end = new Date(start + "T12:00:00Z");
      end.setUTCDate(end.getUTCDate() + days - 1);
      const validParty = state === "ready" &&
        [form.elements.travelDate, form.elements.travelers, form.elements.flightChildren, form.elements.flightInfants, ...childFields]
          .every((field) => field.validity.valid) && Number.isFinite(end.getTime());
      const outbound = validParty && from && to && from.code !== to.code;
      const inbound = validParty && back && from && back.code !== from.code;
      const ready = outbound || inbound;
      const note = document.createElement("p");
      const roundTrip = outbound && inbound && to.code === back.code && days > 1;
      note.textContent = ready
        ? roundTrip
          ? tr("Booking.com Flights opens in a new tab with your search details.",
            "بحث الطيران على Booking.com بيفتح بتبويب جديد مع تفاصيل رحلتك.")
          : outbound && inbound
            ? tr("Different airports or travel dates? These links open two separate one-way searches on Booking.com.",
              "هاي الروابط بتفتح بحثين منفصلين لكل اتجاه على Booking.com.")
            : tr("One flight search is ready. We could not match an airport for the other leg.",
              "بحث طيران واحد جاهز. ما قدرنا نطابق مطار للاتجاه الثاني.")
        : tr("Choose cities, travel dates and traveler details to open flight search.",
          "اختاري المدن والتواريخ وتفاصيل المسافرين حتى يفتح بحث الطيران.");
      const link = (caption, href) => {
        const anchor = document.createElement("a");
        anchor.className = "btn btn--soft";
        anchor.href = href;
        anchor.target = "_blank";
        anchor.rel = "noopener noreferrer";
        anchor.textContent = caption;
        return anchor;
      };
      const buttons = document.createElement("div");
      buttons.className = "planner-flight-links";
      if (ready && roundTrip) {
        buttons.append(link(tr("Open Booking.com Flights", "افتحي طيران Booking.com"),
          searchLink(from, to, start, travelers, childAges, cabin, sort, end.toISOString().slice(0, 10))));
      } else {
        if (outbound) buttons.append(link(tr("Outbound", "الذهاب") + " · " + from.code + " → " + to.code,
          searchLink(from, to, start, travelers, childAges, cabin, sort)));
        if (inbound) buttons.append(link(tr("Return", "العودة") + " · " + back.code + " → " + from.code,
          searchLink(back, from, end.toISOString().slice(0, 10), travelers, childAges, cabin, sort)));
      }
      if (ready) {
        const details = document.createElement("small");
        const dates = new Intl.DateTimeFormat(tr("en", "ar-JO"), { dateStyle: "medium", timeZone: "UTC" });
        const route = roundTrip && stopNames.length === 1 ? from.code + " ↔ " + to.code : [origin, ...stopNames, origin].join(" → ");
        details.dir = "auto";
        details.textContent = [route, dates.formatRange(new Date(start + "T12:00:00Z"), end),
          travelers + tr(Number(travelers) === 1 ? " adult" : " adults", " بالغ"),
          childAges.length ? childAges.length + tr(childAges.length === 1 ? " child" : " children", " طفل") : "",
          infants ? infants + tr(infants === 1 ? " lap infant" : " lap infants", " رضيع على الحضن") : "",
          window.RoamlyJourney?.translate(cabin) || cabin].filter(Boolean).join(" · ");
        const searchDetails = document.createElement("div");
        searchDetails.className = "planner-flight-handoff-details";
        searchDetails.append(details, note);
        if (infants) {
          const infantNote = document.createElement("p");
          infantNote.textContent = tr("Add lap infants on Booking.com before choosing a fare.",
            "أضيفي الرضّع على الحضن في Booking.com قبل اختيار التذكرة.");
          searchDetails.append(infantNote);
        }
        host.replaceChildren(searchDetails, buttons);
      } else {
        host.replaceChildren(note);
      }
    }

    fields.forEach((name, index) => {
      for (const event of ["input", "change"]) {
        form.elements[name].addEventListener(event, () => {
          selected[name] = { code: form.elements[name].value, place: normalize(currentPlaces()[index]) };
          render();
        });
      }
    });
    form.addEventListener("change", render);
    // Scheduled airports with IATA codes from the public-domain OurAirports dataset.
    fetch("data/airports.json")
      .then((response) => {
        if (!response.ok) throw new Error("Airport catalog unavailable");
        return response.json();
      }).then((data) => {
        catalog = data;
        for (const code of Object.keys(catalog)) {
          names.set(normalize(code), code);
          for (const display of displayNames) {
            const name = display.of(code);
            if (name) names.set(normalize(name), code);
          }
        }
        state = "ready";
        render();
      }).catch(() => {
        state = "unavailable";
        render();
      });
    return {
      render,
      restore(preferences) {
        const places = currentPlaces();
        fields.forEach((name, index) => {
          selected[name] = { code: preferences[name] || "", place: normalize(places[index]) };
        });
        render();
      },
    };
  }

  window.RoamlyAirports = {
    mount,
    rentalUrl(code) {
      return Object.hasOwn(rentalAirports, code)
        ? "https://www.booking.com/cars/airport/" + rentalAirports[code] + "/" + code.toLowerCase() + ".en-gb.html"
        : "https://www.booking.com/cars/index.html";
    },
  };
})();
