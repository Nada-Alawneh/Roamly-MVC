(function () {
  "use strict";
  const options = [
    { id: "economy", mode: "Self-drive rental", gearbox: "Manual", capacity: 4, perGroup: true, rate: 36, title: ["Economy car", "سيارة اقتصادية"], facts: ["Manual · up to 4 travelers", "جير عادي · حتى ٤ مسافرين"] },
    { id: "compact", mode: "Self-drive rental", gearbox: "Automatic", capacity: 4, perGroup: true, rate: 52, title: ["Compact car", "سيارة صغيرة"], facts: ["Automatic · up to 4 travelers", "أوتوماتيك · حتى ٤ مسافرين"] },
    { id: "suv", mode: "Self-drive rental", gearbox: "Automatic", capacity: 6, perGroup: true, rate: 78, title: ["Family SUV", "سيارة SUV عائلية"], facts: ["Automatic · up to 6 travelers", "أوتوماتيك · حتى ٦ مسافرين"] },
    { id: "driver", mode: "Private car with driver", capacity: 3, perGroup: true, rate: 95, title: ["Private sedan with driver", "سيارة خاصة مع سائق"], facts: ["Up to 3 travelers · arrange pickup", "حتى ٣ مسافرين · نسّقي موقع الاستقبال"] },
    { id: "minivan", mode: "Private car with driver", capacity: 7, perGroup: true, rate: 135, title: ["Private minivan with driver", "ميني فان مع سائق"], facts: ["Up to 7 travelers · arrange pickup", "حتى ٧ مسافرين · نسّقي موقع الاستقبال"] },
    { id: "transit", mode: "Public transport", rate: 7, title: ["Local transit budget", "ميزانية المواصلات العامة"], facts: ["Plan for bus, metro or tram where available", "للباص أو المترو أو الترام حسب المتاح بالوجهة"] },
    { id: "walk", mode: "Walking and public transport", rate: 4, title: ["Walk and use transit", "مشي ومواصلات عامة"], facts: ["Short walks plus occasional transit", "مشي لمسافات قصيرة وتنقّل بالمواصلات عند الحاجة"] },
    { id: "taxi", mode: "Taxi and ride-hailing", capacity: 4, perGroup: true, rate: 26, title: ["Taxi allowance", "ميزانية تاكسي"], facts: ["Allowance for local rides · up to 4 travelers", "تقدير للمشاوير المحلية · حتى ٤ مسافرين"] },
  ];
  function mount(form, readStops) {
    const rental = form.querySelector("[data-booking-rental]");
    const chosen = new Map();
    const key = (position, destination) => position + ":" + destination;
    const travelers = () => window.RoamlyJourney.partyCount() || 1;
    const total = (option, days) => option.rate * days * (option.perGroup ? 1 : travelers());
    const hasSeats = (option) => !option.capacity || option.capacity >= travelers();
    function values() {
      return readStops().flatMap((stop, position) => {
        const choice = options.find((option) => option.id === chosen.get(key(position, stop.destination)) && hasSeats(option));
        return choice ? [{ id: choice.id, stopIndex: position, destination: stop.destination, days: stop.days,
          title: choice.title[0], titleAr: choice.title[1], total: total(choice, stop.days) }] : [];
      });
    }
    function render() { rental.href = window.RoamlyAirports.rentalUrl(form.elements.arrivalAirport.value); }
    return { render, values, restore(entries) {
      chosen.clear();
      for (const entry of entries) chosen.set(key(entry.stopIndex, entry.destination), entry.id);
      render();
    } };
  }
  window.RoamlyTransport = { mount };
})();
