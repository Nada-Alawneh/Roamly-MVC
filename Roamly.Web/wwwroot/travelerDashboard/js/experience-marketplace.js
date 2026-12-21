(function () {
  "use strict";
  var categories = window.RoamlySupplierServices.categories;
  var serviceTypes = window.RoamlySupplierServices.serviceTypes;
  var SERVICES_KEY = "roamly-market-services",
    REQUESTS_KEY = "roamly-market-requests",
    ACCOUNTS_KEY = "roamlyLocalAccounts";
  function read(key, fallback) {
    try {
      return JSON.parse(localStorage.getItem(key) || JSON.stringify(fallback));
    } catch (error) {
      return fallback;
    }
  }
  function write(key, value) {
    localStorage.setItem(key, JSON.stringify(value));
  }
  function esc(v) {
    return String(v == null ? "" : v).replace(/[&<>"']/g, function (c) {
      return { "&": "&amp;", "<": "&lt;", ">": "&gt;", '"': "&quot;", "'": "&#39;" }[c];
    });
  }
  function currentEmail() {
    return (
      sessionStorage.getItem("roamlySignedInEmail") ||
      localStorage.getItem("roamlySignedInEmail") ||
      ""
    ).toLowerCase();
  }
  function category(id) {
    return (
      categories.find(function (c) {
        return c.id === id;
      }) || categories[0]
    );
  }
  var categoryDetailLabels = {
    equipment: {
      rentalPeriod: "Rental period",
      equipmentCondition: "Equipment condition",
      includedItems: "Items included",
      pickupDelivery: "Collection or delivery",
    },
    sports: {
      activityLevel: "Activity level",
      ageRequirements: "Age and participant requirements",
      safetyEquipment: "Safety equipment and instruction",
      weatherPolicy: "Weather and water conditions",
    },
    reserves: {
      accessType: "Entry and access",
      siteFacilities: "Facilities and amenities",
      conservationRules: "Conservation and visitor rules",
      accommodationType: "Stay or campsite details",
    },
    transport: {
      vehicleType: "Vehicle and onboard features",
      routeCoverage: "Route planning and pickup coordination",
      luggageCapacity: "Passenger and luggage capacity",
      driverCredentials: "Driver and operating credentials",
    },
  };
  function categoryDetailMarkup(service) {
    var labels = categoryDetailLabels[service.category] || {},
      details = service.categoryDetails || {},
      rows = Object.keys(labels).filter(function (key) {
        return details[key];
      });
    return rows.length
      ? '<div class="market-category-details">' +
          rows
            .map(function (key) {
              return (
                "<div><span>" + esc(labels[key]) + "</span><strong>" + esc(details[key]) + "</strong></div>"
              );
            })
            .join("") +
          "</div>"
      : "";
  }
  function message(text) {
    var el = document.getElementById("supplier-toast");
    if (!el) return;
    el.textContent = text;
    el.classList.add("is-visible");
    clearTimeout(message.timer);
    message.timer = setTimeout(function () {
      el.classList.remove("is-visible");
    }, 2400);
  }
  const currentAccount = () => window.RoamlyPlatform.account();
  function marketplace() {
    var account = currentAccount();
    if (account && account.role !== "traveler") {
      location.href = "index.html";
      return;
    }
    var travelerEmail = account ? account.email : "",
      services = read(SERVICES_KEY, []),
      requests = read(REQUESTS_KEY, []),
      filter = document.getElementById("market-filter"),
      sort = document.getElementById("market-sort"),
      list = document.getElementById("market-list"),
      dialog = document.getElementById("booking-dialog"),
      form = document.getElementById("booking-form"),
      ratingDialog = document.getElementById("ratingDialog"),
      ratingForm = document.getElementById("ratingForm"),
      plannerParams = new URLSearchParams(location.search),
      plannerDate = plannerParams.get("travelDate") || "",
      plannerTravelers = plannerParams.get("travelers") || "1",
      plannerDuration = plannerParams.get("duration") || "",
      plannerBudget = plannerParams.get("budget") || "",
      plannerStyle = plannerParams.get("style") || "";
    var plannerOrigin = plannerParams.get("origin") || "",
      plannerNotes = plannerParams.get("tripNotes") || "",
      preferredSupplierId = plannerParams.get("supplierId") || "",
      plannerContext = null;
    try {
      plannerContext = JSON.parse(sessionStorage.getItem("roamlyAdventurePlannerContext") || "null");
    } catch (error) {}
    var destinationParams = new URLSearchParams(location.search),
      destinationValue = destinationParams.get("destination") || "",
      destinationCountry =
        destinationValue.indexOf(",") >= 0
          ? destinationValue.split(",").pop().trim()
          : destinationValue.trim(),
      plannerContextMatches =
        plannerContext &&
        plannerContext.destination === destinationValue &&
        (!preferredSupplierId || String(plannerContext.supplierId) === preferredSupplierId) &&
        (!plannerDate || plannerContext.travelDate === plannerDate) &&
        (!plannerTravelers || String(plannerContext.travelers) === plannerTravelers) &&
        (!plannerParams.get("serviceType") ||
          plannerContext.experienceType === plannerParams.get("serviceType")) &&
        (!plannerStyle || plannerContext.style === plannerStyle) &&
        (!plannerParams.get("providerStyle") ||
          plannerContext.providerStyle === plannerParams.get("providerStyle")),
      plannerItinerary =
        plannerContextMatches && Array.isArray(plannerContext.itinerary) ? plannerContext.itinerary : [];
    var destinationNote = document.getElementById("marketDestinationNote");
    if (destinationNote && destinationValue) {
      destinationNote.hidden = false;
      destinationNote.textContent =
        "Explore available experiences for your trip. Confirm the provider can serve your destination before booking: " +
        destinationValue +
        ". ";
    }
    var inbox = document.querySelector("[data-market-inbox]");
    var chatsView =
      inbox &&
      (plannerParams.get("view") === "chats" ||
        plannerParams.has("booking") ||
        location.hash === "#booking-requests");
    const interests = ["Adventure & Nature", "Culinary & Food", "Culture & History"];
    const interestFor = ({ category }) =>
      ["cooking", "farms"].includes(category)
        ? interests[1]
        : ["guides", "crafts"].includes(category)
          ? interests[2]
          : interests[0];
    const preferred = (plannerParams.get("interests") || plannerStyle).split("|");
    filter.replaceChildren(
      new Option("All interests", "all"),
      ...interests.map((name) => new Option(name, name)),
    );
    if (preferred.length === 1 && interests.includes(preferred[0])) filter.value = preferred[0];
    function render() {
      if (chatsView) {
        renderRequests();
        return;
      }
      var supplierAccounts = new Map(
        read(ACCOUNTS_KEY, [])
          .filter(function (item) {
            return item.role === "supplier";
          })
          .map(function (item) {
            return [item.id, item];
          }),
      );
      var selected = filter.value,
        order = sort.value,
        items = services.filter(function (service) {
          return (
            window.RoamlyPlatform.isBookableSupplierOffer(
              service,
              supplierAccounts.get(service.supplierId),
            ) &&
            (!selected || selected === "all" || interestFor(service) === selected) &&
            (!preferredSupplierId || String(service.supplierId) === preferredSupplierId)
          );
        });
      if (order === "rating")
        items.sort(function (a, b) {
          return averageRating(b) - averageRating(a);
        });
      else if (order === "price")
        items.sort(function (a, b) {
          return (Number(a.price) || Infinity) - (Number(b.price) || Infinity);
        });
      else
        items.sort(function (a, b) {
          return (
            Number(preferred.includes(interestFor(b))) - Number(preferred.includes(interestFor(a))) ||
            a.supplierName.localeCompare(b.supplierName)
          );
        });
      document.getElementById("market-count").textContent = items.length + " services";
      list.innerHTML = items.length
        ? items
            .map(function (service) {
              var c = category(service.category),
                inventory = service.category === "equipment",
                rating = averageRating(service),
                capacityLabel = inventory
                  ? "Available units"
                  : service.category === "reserves"
                    ? "Guest capacity"
                    : service.category === "transport"
                      ? "Passenger seats"
                      : "Travelers",
                priceUnit =
                  service.priceUnit === "person"
                    ? "person"
                    : inventory
                      ? "item / day"
                      : service.category === "reserves"
                        ? "guest / night"
                        : service.category === "transport"
                          ? "vehicle"
                          : "person";
              var teamMarkup =
                (service.team || [])
                  .map(function (member) {
                    return (
                      '<div class="market-team-member"><strong>' +
                      esc(member.name) +
                      "</strong><span>" +
                      esc(member.role) +
                      (member.experience ? " · " + esc(member.experience) : "") +
                      (member.languages ? " · " + esc(member.languages) : "") +
                      "</span></div>"
                    );
                  })
                  .join("") || '<p class="market-team-empty">Team details available from the provider.</p>';
              return (
                '<article class="market-card"><div class="market-card__top"><span class="market-card__icon"><i class="fa-solid ' +
                c.icon +
                '"></i></span><span class="market-rating">' +
                (rating
                  ? '<i class="fa-solid fa-star"></i> ' +
                    rating.toFixed(1) +
                    " (" +
                    (service.ratings || []).length +
                    ")"
                  : "New · no reviews") +
                "</span></div><h2>" +
                esc(service.title) +
                '</h2><p class="market-card__provider">' +
                esc(service.supplierName || "Outdoor provider") +
                " · " +
                esc(c.name) +
                '</p><p class="market-card__description">' +
                esc(service.description) +
                '</p><div class="supplier-tags"><span class="supplier-tag">' +
                esc(service.serviceType) +
                '</span></div><div class="market-service-details">' +
                (service.duration
                  ? '<span><i class="fa-regular fa-clock"></i> ' + esc(service.duration) + "</span>"
                  : "") +
                (service.difficulty
                  ? '<span><i class="fa-solid fa-person-hiking"></i> ' + esc(service.difficulty) + "</span>"
                  : "") +
                (service.capacity
                  ? '<span><i class="fa-solid fa-people-group"></i> ' +
                    esc(capacityLabel) +
                    ": " +
                    esc(service.capacity) +
                    "</span>"
                  : "") +
                (service.meetingPoint
                  ? '<span><i class="fa-solid fa-location-dot"></i> ' +
                    esc(service.meetingPoint) +
                    "</span>"
                  : "") +
                "</div>" +
                categoryDetailMarkup(service) +
                (inventory
                  ? '<div class="market-inventory-note"><i class="fa-solid fa-boxes-stacked"></i> Rental inventory · confirm availability with the company</div>'
                  : '<div class="market-team-list"><strong>Your team</strong>' + teamMarkup + "</div>") +
                '<div class="market-card__meta"><span>Price</span><strong>' +
                (service.price
                  ? esc(window.RoamlyPlatform.formatOfferPrice(service.price, service.currency)) +
                    " / " +
                    priceUnit
                  : "Ask provider") +
                '</strong></div><div class="market-booking-actions"><button class="btn-admin-secondary" type="button" data-book="' +
                esc(service.id) +
                '">Ask a question</button><button class="btn-gold" type="button" data-direct-book="' +
                esc(service.id) +
                '">Book now</button></div></article>'
              );
            })
            .join("")
        : '<div class="supplier-empty" style="grid-column:1/-1">No providers have published services here yet. Check back soon.</div>';
      renderRequests();
    }
    function averageRating(s) {
      var ratings = s.ratings || [];
      return ratings.length
        ? ratings.reduce(function (sum, item) {
            return sum + Number(item.value);
          }, 0) / ratings.length
        : 0;
    }
    function renderRequests() {
      if (inbox && !chatsView) return;
      var host = document.getElementById("traveler-requests"),
        open = host.querySelector(".market-chat[open] .request-card"),
        mine = travelerEmail
          ? requests.filter(function (r) {
              return !r.tripOnly && r.travelerEmail === travelerEmail;
            })
          : [];
      if (inbox)
        mine.sort(function (a, b) {
          return (b.messages?.at(-1)?.at || b.createdAt || "").localeCompare(
            a.messages?.at(-1)?.at || a.createdAt || "",
          );
        });
      host.innerHTML = mine.length
        ? mine
            .map(function (r) {
              var s = services.find(function (x) {
                  return x.id === r.serviceId;
                }),
                rated =
                  s &&
                  (s.ratings || []).some(function (x) {
                    return x.travelerEmail === travelerEmail;
                  }),
                equipment = (s && s.category === "equipment") || r.category === "equipment",
                quantityLabel = equipment
                  ? "item(s)"
                  : r.category === "transport"
                    ? "passenger(s)"
                    : r.category === "reserves"
                      ? "guest(s)"
                      : "traveler(s)";
              return (
                '<article class="request-card" data-request-id="' +
                esc(r.id) +
                '" data-reopen="' +
                (open?.dataset.requestId === r.id) +
                '"><div class="request-card__header"><div><h3>' +
                esc(s ? s.title : r.serviceTitle || "Adventure service") +
                " · " +
                esc(r.supplierName) +
                "</h3><p>" +
                esc(r.date || "Flexible date") +
                " · " +
                esc(r.travelers) +
                " " +
                quantityLabel +
                "</p><p>" +
                esc(r.message || "Booking request sent.") +
                '</p></div><span class="request-status">' +
                esc(r.status) +
                '</span></div><div class="request-messages">' +
                (r.messages || [])
                  .map(function (m) {
                    return (
                      '<div class="request-message ' +
                      (m.kind === "notification" ? "request-message--notice" : "") +
                      '"><strong>' +
                      esc(m.from) +
                      ":</strong> " +
                      esc(m.text) +
                      "</div>"
                    );
                  })
                  .join("") +
                '</div><form class="request-reply" data-traveler-reply="' +
                esc(r.id) +
                '"><input name="reply" required maxlength="600" placeholder="Message the provider"><button class="btn-gold">Send</button></form>' +
                ((r.status === "Confirmed" || r.status === "Completed") && !rated
                  ? '<p><button class="supplier-small-btn" data-rate="' +
                    esc(r.serviceId) +
                    '">Rate this service</button></p>'
                  : rated
                    ? '<p class="supplier-tag">You rated this service</p>'
                    : "") +
                "</article>"
              );
            })
            .join("")
        : '<div class="supplier-empty">' +
          (travelerEmail
            ? "Booking requests and provider replies will appear here."
            : "Sign in as a traveler to send booking requests and keep conversations.") +
          "</div>";
    }
    window.addEventListener("storage", function (event) {
      if (event.key === REQUESTS_KEY) {
        requests = read(REQUESTS_KEY, []);
        render();
      }
      if (event.key === SERVICES_KEY) {
        services = read(SERVICES_KEY, []);
        render();
      }
    });
    filter.addEventListener("change", render);
    sort.addEventListener("change", render);
    list.addEventListener("click", function (e) {
      var b = e.target.closest("[data-book]");
      if (!b) return;
      if (!account) {
        const resume = new URLSearchParams(location.search);
        resume.set("inquire", b.dataset.book);
        location.href = "sign-in.html?next=" + encodeURIComponent("adventure-marketplace.html?" + resume);
        return;
      }
      var s = services.find(function (x) {
        return x.id === b.dataset.book;
      });
      if (!s) return;
      form.reset();
      var requestMessage = form.elements.namedItem("message"),
        requestContext = [
          plannerOrigin ? "Starting from " + plannerOrigin : "",
          destinationValue ? "Trip to " + destinationValue : "",
          plannerDate ? "Preferred date: " + plannerDate : "",
          plannerTravelers ? plannerTravelers + " travelers" : "",
          plannerDuration,
          plannerNotes ? "Traveler notes: " + plannerNotes : "",
        ]
          .filter(Boolean)
          .join(" · ");
      if (requestMessage)
        requestMessage.value =
          "Hello, I am interested in this experience. Please confirm availability and the final price." +
          (requestContext ? "\n\nTrip details: " + requestContext : "");
      form.elements.supplierId.value = s.supplierId;
      form.elements.serviceId.value = s.id;
      document.getElementById("booking-title").textContent = s.title;
      dialog.querySelector(".supplier-eyebrow").textContent =
        s.category === "equipment" ? "EQUIPMENT RENTAL REQUEST" : "CONTACT PROVIDER";
      form.elements.travelers.closest("label").firstChild.textContent =
        s.category === "equipment"
          ? "Items needed"
          : s.category === "transport"
            ? "Passengers"
            : s.category === "reserves"
              ? "Guests"
              : "Travelers";
      form.elements.travelers.max = s.capacity || "";
      form.elements.travelers.value = Math.min(
        Number(form.elements.travelers.value) || 1,
        Number(s.capacity) || 1,
      );
      dialog.showModal();
    });
    list.addEventListener(
      "click",
      function (event) {
        if (!event.target.closest("[data-book]")) return;
        window.setTimeout(function () {
          var dateInput = form.elements.date,
            quantityInput = form.elements.travelers;
          if (dateInput && plannerDate) dateInput.value = plannerDate;
          if (quantityInput && plannerTravelers)
            quantityInput.value = Math.max(
              1,
              Math.min(Number(plannerTravelers) || 1, Number(quantityInput.max) || 20),
            );
        }, 0);
      },
      true,
    );
    form.addEventListener("submit", function (e) {
      if (e.submitter && e.submitter.value === "cancel") return;
      e.preventDefault();
      if (!account) return;
      var data = new FormData(form),
        s = services.find(function (x) {
          return x.id === data.get("serviceId");
        });
      if (
        !s ||
        (window.RoamlyCommerce &&
          !window.RoamlyCommerce.services().some(function (offer) {
            return offer.id === s.id;
          }))
      )
        return;
      requests.push({
        id: "request-" + Date.now().toString(36),
        serviceId: s.id,
        supplierId: s.supplierId,
        supplierName: s.supplierName || "Provider",
        serviceTitle: s.title,
        serviceType: s.serviceType,
        category: s.category,
        destinationCountry: destinationCountry,
        tripContext: {
          origin: plannerOrigin,
          destination: destinationValue,
          style: plannerStyle,
          providerStyle: plannerParams.get("providerStyle") || "",
          duration: plannerDuration,
          budget: plannerBudget,
          travelDate: plannerDate,
          notes: plannerNotes,
          itinerary: plannerItinerary,
        },
        serviceSnapshot: {
          title: s.title,
          serviceType: s.serviceType,
          description: s.description || "",
          price: s.price || "",
          priceUnit:
            s.priceUnit === "person"
              ? "person"
              : s.category === "equipment"
                ? "item / day"
                : s.category === "reserves"
                  ? "guest / night"
                  : s.category === "transport"
                    ? "vehicle"
                    : "traveler",
          duration: s.duration || "",
          difficulty: s.difficulty || "",
          capacity: s.capacity || "",
          meetingPoint: s.meetingPoint || "",
          availability: s.availability || "",
          coverImage: s.coverImage || "",
          categoryDetails: s.categoryDetails || {},
          included: s.included || "",
          requirements: s.requirements || "",
          safety: s.safety || "",
        },
        teamSnapshot: (s.team || []).map(function (m) {
          return {
            employeeId: m.employeeId || "",
            name: m.name,
            role: m.role,
            experience: m.experience || "",
            languages: m.languages || "",
            qualifications: m.qualifications || "",
            bio: m.bio || "",
          };
        }),
        travelerEmail: account.email,
        travelerName: account.name,
        date: String(data.get("date") || ""),
        travelers: Number(data.get("travelers")) || 1,
        message: String(data.get("message") || "").trim(),
        status: "Inquiry",
        messages: [],
        createdAt: new Date().toISOString(),
      });
      write(REQUESTS_KEY, requests);
      dialog.close();
      if (inbox) {
        sessionStorage.removeItem("roamlyOpenLatestThread");
        location.href =
          "adventure-marketplace.html?view=chats&booking=" + encodeURIComponent(requests.at(-1).id);
        return;
      }
      renderRequests();
      document.querySelector(".market-requests").scrollIntoView({ behavior: "smooth", block: "start" });
    });
    document.getElementById("traveler-requests").addEventListener("click", function (e) {
      var b = e.target.closest("[data-rate]");
      if (!b || !account) return;
      var service = services.find(function (s) {
          return s.id === b.dataset.rate;
        }),
        eligible = requests.some(function (r) {
          return (
            r.serviceId === b.dataset.rate &&
            r.travelerEmail === travelerEmail &&
            (r.status === "Confirmed" || r.status === "Completed")
          );
        });
      if (!service || !eligible) return;
      ratingForm.reset();
      ratingForm.elements.serviceId.value = b.dataset.rate;
      ratingDialog.showModal();
    });
    ratingForm.addEventListener("submit", function (event) {
      event.preventDefault();
      var data = new FormData(ratingForm),
        serviceId = String(data.get("serviceId") || ""),
        value = Number(data.get("rating")),
        service = services.find(function (item) {
          return item.id === serviceId;
        }),
        eligible = requests.some(function (request) {
          return (
            request.serviceId === serviceId &&
            request.travelerEmail === travelerEmail &&
            (request.status === "Confirmed" || request.status === "Completed")
          );
        });
      if (
        !service ||
        !eligible ||
        !Number.isInteger(value) ||
        value < 1 ||
        value > 5 ||
        (service.ratings || []).some(function (item) {
          return item.travelerEmail === travelerEmail;
        })
      )
        return;
      service.ratings = service.ratings || [];
      service.ratings.push({
        travelerEmail: travelerEmail,
        value: value,
        createdAt: new Date().toISOString(),
      });
      write(SERVICES_KEY, services);
      ratingDialog.close();
      render();
    });
    ratingDialog.querySelectorAll("[data-close-rating]").forEach(function (button) {
      button.addEventListener("click", function () {
        ratingDialog.close();
      });
    });
    document.getElementById("traveler-requests").addEventListener("submit", function (e) {
      var f = e.target.closest("[data-traveler-reply]");
      if (!f) return;
      e.preventDefault();
      if (!account) return;
      requests = read(REQUESTS_KEY, []);
      var req = requests.find(function (r) {
          return r.id === f.dataset.travelerReply && r.travelerEmail === travelerEmail;
        }),
        text = String(new FormData(f).get("reply") || "").trim();
      if (!req || !text) return;
      req.messages = req.messages || [];
      req.messages.push({
        from: account.name,
        sender: "traveler",
        text: text,
        at: new Date().toISOString(),
      });
      write(REQUESTS_KEY, requests);
      renderRequests();
    });
    window.addEventListener("storage", function (event) {
      if (event.key !== REQUESTS_KEY) return;
      requests = read(REQUESTS_KEY, []);
      renderRequests();
      document.dispatchEvent(new CustomEvent("roamly:marketplace-updated"));
    });
    render();
    if (account && plannerParams.has("inquire")) {
      const url = new URL(location.href);
      const target = url.searchParams.get("inquire");
      url.searchParams.delete("inquire");
      history.replaceState(null, "", url);
      [...list.querySelectorAll("[data-book]")].find(button => button.dataset.book === target)?.click();
    }
  }
  if (document.getElementById("market-list")) marketplace();
})();
