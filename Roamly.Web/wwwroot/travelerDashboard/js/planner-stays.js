(function () {
  "use strict";

  // Historic hotel choices are still readable in saved plans.
  const catalog = {
    istanbul: [
      ["glamour", "Glamour Hotel Istanbul Sirkeci", "فندق غلامور إسطنبول سيركجي", 86],
      ["pera", "Pera Palace Hotel", "فندق بيرا بالاس", 245],
      ["four-seasons", "Four Seasons Istanbul at Sultanahmet", "فندق فور سيزونز إسطنبول السلطان أحمد", 530],
    ],
    antalya: [
      ["akra", "Akra Antalya", "أكرا أنطاليا", 160],
      ["mardan", "Titanic Mardan Palace", "تيتانيك ماردان بالاس", 265],
    ],
  };
  const aliases = { "إسطنبول": "istanbul", "اسطنبول": "istanbul", "أنطاليا": "antalya", "انطاليا": "antalya" };
  const tr = (en, ar) => document.documentElement.lang === "ar" ? ar : en;
  function properties(destination) {
    const city = destination.split(/[,،]/)[0].trim().toLowerCase();
    return (catalog[aliases[city] || city] || []).map(([id, name, nameAr, rate]) => ({ id, name, nameAr, rate }));
  }
  function node(tag, content = "", className = "") {
    const element = document.createElement(tag);
    element.textContent = content;
    element.className = className;
    return element;
  }
  const nightsAt = (stop, index, stops) => Math.max(0, stop.days - (index === stops.length - 1 ? 1 : 0));
  function bookingUrl(stops, index, travelDate, travelers, rooms, children = []) {
    const booking = new URL("https://www.booking.com/searchresults.html");
    const stop = stops[index];
    const arrival = new Date(travelDate + "T12:00:00Z");
    const nights = nightsAt(stop, index, stops);
    if (nights && !Number.isNaN(arrival.valueOf())) {
      const offset = stops.slice(0, index).reduce((sum, entry) => sum + entry.days, 0);
      arrival.setUTCDate(arrival.getUTCDate() + offset);
      booking.searchParams.set("checkin", arrival.toISOString().slice(0, 10));
      arrival.setUTCDate(arrival.getUTCDate() + nights);
      booking.searchParams.set("checkout", arrival.toISOString().slice(0, 10));
    }
    booking.searchParams.set("ss", stop.destination);
    booking.searchParams.set("group_adults", String(Number(travelers) || 1));
    if (children.length) {
      booking.searchParams.set("group_children", String(children.length));
      children.forEach((age) => booking.searchParams.append("age", age));
    }
    if (Number(rooms) >= 1) booking.searchParams.set("no_rooms", String(Number(rooms)));
    return booking.href;
  }

  function mount(form, readStops) {
    const host = form.querySelector("[data-stay-results]");
    const chosen = new Map();
    let stopIndex = 0;
    const key = (index, destination) => index + ":" + destination.trim().toLowerCase();
    const field = (name) => form.elements[name].value;

    function render() {
      if (host.closest("[hidden]")) return;
      const stops = readStops().filter((stop) => stop.destination);
      host.replaceChildren();
      if (!stops.length) {
        host.append(node("p", tr("Add a destination before comparing stays.", "أضيفي وجهة قبل مقارنة الإقامات."), "stay-note"));
        return;
      }
      stopIndex = Math.min(stopIndex, stops.length - 1);
      const stop = stops[stopIndex];
      const nights = nightsAt(stop, stopIndex, stops);
      host.append(node("h4", tr("Choose a stay", "اختاري إقامة")));
      const selector = node("div", "", "stay-stop-picker");
      stops.forEach((item, index) => {
        const button = node("button", item.destination, "btn btn--soft");
        button.type = "button";
        button.setAttribute("aria-pressed", String(index === stopIndex));
        if (chosen.has(key(index, item.destination)) && nightsAt(item, index, stops)) {
          button.append(node("span", " ✓", "stay-stop-selected"));
        }
        button.addEventListener("click", () => {
          stopIndex = index;
          render();
          host.querySelectorAll(".stay-stop-picker button")[index]?.focus({ preventScroll: true });
        });
        selector.append(button);
      });
      host.append(selector);
      const handoff = node("div", "", "planner-partner-handoff");
      const liveSearch = node("a", tr("Continue to Booking.com Stays", "تابعي الإقامة على Booking.com"), "btn btn--soft");
      const childAges = [...form.querySelectorAll("[data-flight-child-ages] select")].map((select) => select.value);
      const infantAges = Array.from({ length: Number(field("flightInfants")) || 0 }, () => "0");
      liveSearch.href = bookingUrl(stops, stopIndex, field("travelDate"), field("travelers"), field("stayRooms"), childAges.concat(infantAges));
      liveSearch.target = "_blank";
      liveSearch.rel = "noopener noreferrer";
      const maps = node("a", tr("Find hotels on the map", "شوفي الفنادق على الخريطة"), "btn btn--soft");
      maps.href = "https://www.google.com/maps/search/?api=1&query=" + encodeURIComponent("Hotels in " + stop.destination);
      maps.target = "_blank";
      maps.rel = "noopener noreferrer";
      const links = node("div", "", "planner-stay-partner-links");
      links.append(liveSearch, maps);
      handoff.append(node("p", nights
        ? tr("Check prices and availability on Booking.com, or explore hotel locations on the map.",
          "شيّكي الأسعار والتوفّر على Booking.com، أو شوفي مواقع الفنادق على الخريطة.")
        : tr("Browse hotels for this stop, or see where they are on the map.",
          "تصفّحي فنادق هالمحطة أو شوفي مواقعها على الخريطة.")), links);
      host.append(handoff);
      if (!nights) {
        host.append(node("p", tr("No overnight stay at this stop.", "هالمحطة ما فيها مبيت."), "stay-note"));
        return;
      }
    }
    return {
      render,
      restore(stays) {
        chosen.clear();
        stopIndex = 0;
        for (const stay of stays) chosen.set(key(stay.stopIndex, stay.destination), stay.id);
        render();
      },
      values() {
        const stops = readStops();
        return stops.flatMap((stop, index) => {
          const property = properties(stop.destination).find(({ id }) => id === chosen.get(key(index, stop.destination)));
          const nights = nightsAt(stop, index, stops);
          return property && nights ? [{ id: property.id, stopIndex: index, destination: stop.destination, name: property.name,
            nameAr: property.nameAr, nights, rate: property.rate }] : [];
        });
      },
    };
  }

  window.RoamlyStays = { mount, bookingUrl, nightsAt };
})();
