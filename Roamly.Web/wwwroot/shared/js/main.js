/* Roamly: behaviour shared by the public and traveler pages */

function initMenu() {
  var toggleButton = document.querySelector("[data-menu-toggle]");
  if (toggleButton === null) { return; }
  var header = toggleButton.closest(".site-header");
  toggleButton.addEventListener("click", function () {
    var isOpen = header.toggleAttribute("data-open");
    if (isOpen === true) { toggleButton.setAttribute("aria-expanded", "true"); }
    else { toggleButton.setAttribute("aria-expanded", "false"); }
  });
  header.addEventListener("keydown", function (event) {
    if (event.key !== "Escape") return;
    const disclosure = event.target.closest("details[open]");
    if (disclosure) {
      disclosure.open = false;
      disclosure.querySelector("summary")?.focus();
    } else if (header.hasAttribute("data-open")) {
      header.removeAttribute("data-open");
      toggleButton.setAttribute("aria-expanded", "false");
      toggleButton.focus();
    } else return;
    event.preventDefault();
  });
}

function initUserMenu() {
  var toggle = document.getElementById("userMenuToggle");
  var wrap = toggle ? toggle.closest(".user-menu-wrap") : null;
  if (!wrap) return;
  toggle.addEventListener("click", function () {
    var isOpen = wrap.classList.toggle("is-open");
    toggle.setAttribute("aria-expanded", String(isOpen));
  });
  document.addEventListener("click", function (event) {
    if (!wrap.contains(event.target)) {
      wrap.classList.remove("is-open");
      toggle.setAttribute("aria-expanded", "false");
    }
  });
}

/* Home: the plane follows a curved path from the hero to the footer */
function initFlightJourney() {
  var plane = document.getElementById("flightPlane");
  var pathBase = document.getElementById("flightPathBase");
  var pathActive = document.getElementById("flightPathActive");
  var svg = document.getElementById("flightSkySvg");
  var mainEl = document.getElementById("main");
  var footerEl = document.querySelector("footer, .site-footer, .footer");

  if (plane === null || pathBase === null || pathActive === null || svg === null) {
    return;
  }

  var svgNs = "http://www.w3.org/2000/svg";
  var defs = svg.querySelector("defs");
  if (defs === null) {
    defs = document.createElementNS(svgNs, "defs");
    svg.insertBefore(defs, svg.firstChild);
  }

  var baseGrad = document.getElementById("flightBaseGrad");
  if (baseGrad === null) {
    baseGrad = document.createElementNS(svgNs, "linearGradient");
    baseGrad.setAttribute("id", "flightBaseGrad");
    baseGrad.setAttribute("gradientUnits", "userSpaceOnUse");
    baseGrad.setAttribute("x1", "0");
    baseGrad.setAttribute("x2", "0");
    defs.appendChild(baseGrad);
  }

  var activeGrad = document.getElementById("flightActiveGrad");
  if (activeGrad === null) {
    activeGrad = document.createElementNS(svgNs, "linearGradient");
    activeGrad.setAttribute("id", "flightActiveGrad");
    activeGrad.setAttribute("gradientUnits", "userSpaceOnUse");
    activeGrad.setAttribute("x1", "0");
    activeGrad.setAttribute("x2", "0");
    defs.appendChild(activeGrad);
  }

  var radar = document.getElementById("hudTerminal");

  var pathTotalLength = 0;
  var waypoints = [];
  var sectionZones = [];

  function isSectionDark(el) {
    var tag = el.tagName ? el.tagName.toLowerCase() : "";
    if (tag === "footer" || el.classList.contains("site-footer") || el.classList.contains("footer") || el.classList.contains("why") || el.classList.contains("reviews") || el.classList.contains("hero-video-section")) {
      return true;
    }
    return false;
  }

  function addGradStop(grad, offsetPercent, color) {
    var stop = document.createElementNS(svgNs, "stop");
    stop.setAttribute("offset", offsetPercent + "%");
    stop.setAttribute("stop-color", color);
    grad.appendChild(stop);
  }

  function getAllPageSections() {
    var list = [];
    if (mainEl !== null) {
      var mainChildren = mainEl.children;
      for (var m = 0; m < mainChildren.length; m++) {
        var child = mainChildren[m];
        if (!child.classList.contains("flight-journey-tracker") && !child.classList.contains("search-wrap") && child.offsetHeight > 120) {
          list.push(child);
        }
      }
    }
    if (footerEl !== null && list.indexOf(footerEl) === -1 && footerEl.offsetHeight > 100) {
      list.push(footerEl);
    }
    return list;
  }

  function calculateFlightPath() {
    var scrollY = window.scrollY;
    var mainTop = 0;
    if (mainEl !== null) {
      mainTop = mainEl.getBoundingClientRect().top + scrollY;
    }

    var sections = getAllPageSections();
    if (sections.length < 2) { return; }

    var lastSec = sections[sections.length - 1];
    var totalHeight = 0;
    if (footerEl !== null) {
      var footerRect = footerEl.getBoundingClientRect();
      totalHeight = footerRect.top + scrollY - mainTop;
    } else {
      var lastRect = lastSec.getBoundingClientRect();
      totalHeight = (lastRect.top + scrollY - mainTop) + lastRect.height;
    }

    svg.style.height = totalHeight + "px";
    if (svg.parentElement !== null) { svg.parentElement.style.height = totalHeight + "px"; }

    waypoints = [];
    sectionZones = [];

    for (var i = 0; i < sections.length; i++) {
      var sec = sections[i];
      var rect = sec.getBoundingClientRect();
      var secTop = rect.top + scrollY - mainTop;
      var secBottom = secTop + rect.height;
      var dark = isSectionDark(sec);
      sectionZones.push({ top: secTop, bottom: secBottom, dark: dark, el: sec });
    }

    baseGrad.setAttribute("y1", "0");
    baseGrad.setAttribute("y2", String(totalHeight));
    activeGrad.setAttribute("y1", "0");
    activeGrad.setAttribute("y2", String(totalHeight));

    while (baseGrad.firstChild) { baseGrad.removeChild(baseGrad.firstChild); }
    while (activeGrad.firstChild) { activeGrad.removeChild(activeGrad.firstChild); }

    for (var z = 0; z < sectionZones.length; z++) {
      var zone = sectionZones[z];
      var startPct = Math.max(0, Math.min(100, (zone.top / totalHeight) * 100));
      var endPct = Math.max(0, Math.min(100, (zone.bottom / totalHeight) * 100));
      var softGrayColor = "rgba(100, 116, 139, 0.75)";

      addGradStop(baseGrad, startPct.toFixed(2), softGrayColor);
      addGradStop(baseGrad, endPct.toFixed(2), softGrayColor);
      addGradStop(activeGrad, startPct.toFixed(2), softGrayColor);
      addGradStop(activeGrad, endPct.toFixed(2), softGrayColor);
    }

    var dString = "";
    var totalPoints = 100;
    var screenW = window.innerWidth;

    var leftMargin = Math.max(24, screenW * 0.04);
    var rightMargin = screenW - leftMargin;
    var waveWidth = (rightMargin - leftMargin) / 2;
    var midEdge = (leftMargin + rightMargin) / 2;

    var heroSec = document.querySelector(".hero-video-section");
    var heroRect = heroSec ? heroSec.getBoundingClientRect() : null;
    var startY = heroRect ? (heroRect.top + window.scrollY - mainTop) + (heroRect.height * 0.55) : 300;

    for (var p = 0; p <= totalPoints; p++) {
      var t = p / totalPoints;
      var currentY = startY + (t * (totalHeight - startY));
      if (currentY > totalHeight) { currentY = totalHeight; }

      var currentX = midEdge + Math.cos(t * Math.PI * 4) * waveWidth;

      if (p === 0) {
        dString = "M " + rightMargin + " " + startY;
      } else {
        dString = dString + " L " + currentX + " " + currentY;
      }
    }

    waypoints.push({ x: rightMargin, y: startY });
    waypoints.push({ x: leftMargin, y: totalHeight });

    pathBase.setAttribute("d", dString);
    pathActive.setAttribute("d", dString);

    pathTotalLength = pathBase.getTotalLength();
    pathActive.style.strokeDasharray = "8 10";

    updateFlight();
  }

  function getLengthAtY(targetY) {
    var low = 0;
    var high = pathTotalLength;
    for (var iter = 0; iter < 15; iter++) {
      var mid = (low + high) / 2;
      var pt = pathBase.getPointAtLength(mid);
      if (pt.y < targetY) { low = mid; } else { high = mid; }
    }
    return (low + high) / 2;
  }

  function updateFlight() {
    if (pathTotalLength === 0 || waypoints.length < 2) { return; }

    var currentScroll = window.scrollY;
    var mainTop = 0;
    if (mainEl !== null) { mainTop = mainEl.getBoundingClientRect().top + currentScroll; }

    var startY = waypoints[0].y;
    var endY = waypoints[waypoints.length - 1].y;
    var maxScroll = document.documentElement.scrollHeight - window.innerHeight;
    if (maxScroll <= 0) { maxScroll = 1; }

    var progress = currentScroll / maxScroll;
    if (progress < 0) { progress = 0; }
    if (progress > 1) { progress = 1; }

    var viewportTargetY = (currentScroll - mainTop) + (window.innerHeight * (0.38 + progress * 0.35));
    if (viewportTargetY < startY) { viewportTargetY = startY; }
    if (viewportTargetY > endY) { viewportTargetY = endY; }

    var currentLen = getLengthAtY(viewportTargetY);
    var pt = pathBase.getPointAtLength(currentLen);
    var nextLen = Math.min(currentLen + 8, pathTotalLength);
    var nextPt = pathBase.getPointAtLength(nextLen);

    var angleRad = Math.atan2(nextPt.y - pt.y, nextPt.x - pt.x);
    var angleDeg = (angleRad * 180 / Math.PI) + 90;

    var screenX = pt.x;
    var screenY = (pt.y + mainTop) - currentScroll;

    plane.style.transform = "translate3d(" + screenX + "px, " + screenY + "px, 0) rotate(" + angleDeg + "deg)";

    pathActive.style.strokeDasharray = "8 10";
    var dashOffset = Math.max(0, pathTotalLength - currentLen);
    pathActive.style.strokeDashoffset = dashOffset;
    updateRadar(pt.y);
  }

  // The radar names the section the plane is over; each section carries its own label.
  function updateRadar(planeY) {
    if (radar === null) { return; }
    // Never sit on top of the search bar.
    var hud = radar.closest(".flight-hud");
    var search = document.querySelector(".search-widget");
    if (search !== null) {
      var bar = search.getBoundingClientRect(), box = hud.getBoundingClientRect();
      hud.classList.toggle("is-away", bar.bottom > box.top && bar.top < box.bottom);
    }
    var current = sectionZones[0];
    sectionZones.forEach(function (zone) { if (zone.el.dataset.radarEn && planeY >= zone.top) { current = zone; } });
    if (footerEl !== null && footerEl.getBoundingClientRect().top <= window.innerHeight * 0.75) { current = { el: hud }; }
    if (!current || !current.el.dataset.radarEn || radar.dataset.textEn === current.el.dataset.radarEn) { return; }
    radar.dataset.textEn = current.el.dataset.radarEn;
    radar.dataset.textAr = current.el.dataset.radarAr;
    radar.textContent = document.documentElement.lang === "ar" ? radar.dataset.textAr : radar.dataset.textEn;
  }

  window.addEventListener("scroll", updateFlight);
  window.addEventListener("resize", calculateFlightPath);
  window.addEventListener("load", calculateFlightPath);
  setTimeout(calculateFlightPath, 350);
}

/* Sign in and registration */
function initSignInJourney() {
  var form = document.querySelector("[data-signin-form]");
  if (!form) return;

  var film = document.querySelector(".auth-film");
  var filmVideo = document.querySelector(".auth-film__video");
  var routeLayer = document.getElementById("authTakeoffLayer");
  var route = document.getElementById("authTakeoffRoute");
  var revealPath = document.getElementById("authTakeoffReveal");
  var departure = document.getElementById("authTakeoffDeparture");
  var takeoffPlane = document.getElementById("authTakeoffPlane");
  var arrival = document.getElementById("authArrival");
  var reduceMotion = window.matchMedia && window.matchMedia("(prefers-reduced-motion: reduce)").matches;

  function placeIdlePlane() {
    if (!film || !routeLayer || !route || !revealPath || !takeoffPlane || document.body.classList.contains("is-taking-off")) return;
    var width = window.innerWidth;
    var height = window.innerHeight;
    var bounds = film.getBoundingClientRect();
    var startX = bounds.top > height ? width * .78 : bounds.left + bounds.width * .78;
    var startY = bounds.top > height ? height * .87 : bounds.top + bounds.height * .88;
    var planeWidth = Math.min(220, Math.max(155, bounds.width * .19));
    var planeHeight = planeWidth * 150 / 280;
    routeLayer.setAttribute("viewBox", "0 0 " + width + " " + height);
    routeLayer.setAttribute("width", width);
    routeLayer.setAttribute("height", height);
    route.setAttribute("d", "M " + (startX - width * .31) + " " + (startY + height * .07) + " C " + (startX - width * .22) + " " + (startY - height * .14) + ", " + (startX - width * .09) + " " + (startY + height * .13) + ", " + startX + " " + startY);
    revealPath.setAttribute("d", route.getAttribute("d"));
    route.style.strokeDasharray = "5 12";
    route.style.strokeDashoffset = "0";
    var idleRouteLength = revealPath.getTotalLength();
    revealPath.style.strokeDasharray = idleRouteLength + " " + idleRouteLength;
    revealPath.style.strokeDashoffset = "0";
    if (departure) { departure.setAttribute("cx", startX); departure.setAttribute("cy", startY); }
    takeoffPlane.style.width = planeWidth + "px";
    takeoffPlane.style.height = planeHeight + "px";
    takeoffPlane.style.left = startX + "px";
    takeoffPlane.style.top = startY + "px";
    takeoffPlane.style.transform = "translate(-50%,-50%) perspective(900px) rotateX(12deg) rotateY(-8deg) rotate(42deg) scale(1)";
  }
  placeIdlePlane();
  window.addEventListener("resize", placeIdlePlane);

  if (film && filmVideo && !reduceMotion) {
    film.addEventListener("pointermove", function (event) {
      if (event.pointerType === "touch" || window.innerWidth <= 700) return;
      var bounds = film.getBoundingClientRect();
      var x = (event.clientX - bounds.left) / bounds.width - 0.5;
      var y = (event.clientY - bounds.top) / bounds.height - 0.5;
      filmVideo.style.transform = "scale(1) rotateX(" + (-y * 1.8) + "deg) rotateY(" + (x * 2.4) + "deg)";
    });
    film.addEventListener("pointerleave", function () { filmVideo.style.transform = "scale(1)"; });
  }

  var email = form.querySelector('[name="email"]');
  var password = form.querySelector('[name="password"]');
  var confirmPassword = form.querySelector('[name="confirmPassword"]');
  var fullName = form.querySelector('[name="fullName"]');
  var terms = form.querySelector('[name="terms"]');
  var feedback = form.querySelector("[data-auth-message]");
  var title = document.getElementById("auth-title");
  var intro = document.getElementById("authIntro");
  var submitLabel = form.querySelector("[data-submit-label]");
  var switchPrompt = document.querySelector("[data-switch-prompt]");
  var switchButton = document.querySelector("[data-auth-switch]");
  var loginOnly = document.querySelectorAll("[data-login-only]");
  var registerOnly = document.querySelectorAll("[data-register-only]");
  var mode = "login";
  var accountType = form.elements.accountType;
  var passwordField = form.querySelector("[data-password-field]");
  var codeField = form.querySelector("[data-code-field]");
  var codeInput = form.elements.code;
  var codeStart = form.querySelector("[data-code-start]");
  var codeResend = form.querySelector("[data-code-resend]");
  var stepList = form.querySelector("[data-role-steps]");
  var progress = form.querySelector("[data-progress]");
  var backButton = form.querySelector("[data-part-back]");
  // A new account is filled in one short part at a time. Only a host describes her home, her dishes and her days.
  const rolePartNames = { traveler: ["role", "account"], supplier: ["role", "account", "company"], agency: ["role", "account", "company"], host: ["role", "account", "home", "food", "days"] };
  const partCopy = {
    role: ['<span>Join Roamly</span>', "Choose how you will use Roamly."],
    account: ['<span>Your details</span>', "We use them to sign you in and to reach you."],
    company: ['<span>Your business</span>', "Our team checks these details before opening your workspace."],
    home: ['<span>You and your home</span>', "Tell us where you welcome your guests."],
    food: ['<span>Your cooking</span>', "Tap the dishes you cook. The photos help you get chosen."],
    days: ['<span>Your guests</span>', "Choose what suits you. You can change it at any time."]
  };
  let part = 0;
  var applicationLink = document.getElementById("application-inbox-link");
  var resendTimer = 0;
  var canResend = false;

  // The path from a new account to its first page. Each role sees only its own steps.
  const roleSteps = {
    traveler: ["Confirm your email", "Start planning your trip"],
    host: ["Confirm your email", "Roamly reviews your application", "Choose a new password", "Open your free workspace"],
    supplier: ["Confirm your email", "Roamly reviews your application", "Choose a new password", "Pay the one-time registration fee", "Choose a monthly or annual plan and pay", "Open your workspace"]
  };
  roleSteps.agency = roleSteps.supplier;

  function showSteps(role, current) {
    const steps = roleSteps[role];
    form.querySelector("[data-role-next]").hidden = !steps;
    form.querySelector("[data-next-title]").hidden = current >= 0;
    stepList.replaceChildren(...(steps || []).map((text, index) => {
      const item = document.createElement("li");
      item.textContent = text;
      if (index < current) item.className = "is-done";
      if (index === current) item.setAttribute("aria-current", "step");
      return item;
    }));
  }
  var confirmField = confirmPassword.closest("label");
  function partNames() { return rolePartNames[accountType.value]; }
  function currentPart() { return form.querySelector('[data-part="' + (mode === "register" ? partNames()[part] : "account") + '"]'); }
  function showPart(index, focus) {
    part = index;
    const registering = mode === "register", names = partNames(), last = part === names.length - 1;
    form.querySelectorAll("[data-part]").forEach(function (element) { element.hidden = element !== currentPart(); });
    progress.hidden = !registering;
    backButton.hidden = !registering || part === 0;
    form.querySelector("[data-terms-field]").hidden = !registering || !last;
    if (!registering) return;
    progress.replaceChildren(...names.map(function (name, place) {
      const item = document.createElement("li");
      if (place < part) item.className = "is-done";
      if (place === part) item.setAttribute("aria-current", "step");
      item.dataset.userContent = "";
      item.textContent = place < part ? "✓" : place + 1;
      return item;
    }));
    title.innerHTML = partCopy[names[part]][0];
    intro.textContent = partCopy[names[part]][1];
    submitLabel.textContent = last ? "Create Account" : "Continue";
    showSteps(last ? accountType.value : "", -1);
    feedback.hidden = true;
    if (!focus) return;
    form.closest(".auth-panel").scrollTop = 0;
    if (window.innerWidth <= 700) window.scrollTo(0, 0);
    currentPart().querySelector("input:not([type=file]):not([type=checkbox]),select")?.focus({ preventScroll: true });
  }
  function partIsReady() {
    const wrong = [...currentPart().querySelectorAll("input,select,textarea")].find(field => !field.closest("[hidden]") && !field.checkValidity());
    if (wrong) { wrong.reportValidity(); return false; }
    if (partNames()[part] === "account" && password.value !== confirmPassword.value) { showMessage("The two passwords are not the same.", true); return false; }
    if (partNames()[part] === "account" && !/^(?=.*[a-z])(?=.*[A-Z])(?=.*\d)(?=.*[^A-Za-z\d])/.test(password.value)) {
      showMessage("Use at least 6 characters with upper and lower case letters, a number and a symbol.", true);
      return false;
    }
    if (partNames()[part] === "food" && !form.querySelector('[name="host.dishes"]:checked') && !form.elements["host.otherDishes"].value.trim()) {
      showMessage("Choose at least one dish you cook.", true);
      return false;
    }
    return true;
  }
  backButton.addEventListener("click", function () { showPart(part - 1, true); });
  function updateCompanyField() {
    const phoneField = form.querySelector("[data-phone-field]");
    phoneField.hidden = mode !== "register" || accountType.value === "traveler";
    form.elements.phone.required = !phoneField.hidden;
    form.querySelector("[data-password-hint]").hidden = mode !== "register" && mode !== "password";
    const agencyField = form.querySelector("[data-agency-field]");
    agencyField.hidden = mode !== "register" || accountType.value !== "agency";
    form.elements.agencyLicense.required = !agencyField.hidden;
    const supplierField = form.querySelector("[data-supplier-field]");
    supplierField.hidden = mode !== "register" || accountType.value !== "supplier";
    form.elements.supplierRegistration.required = !supplierField.hidden;
    confirmField.hidden = mode !== "register" && mode !== "password";
    confirmPassword.required = !confirmField.hidden;
  }
  form.addEventListener("input", function () { if (mode === "register") feedback.hidden = true; });
  form.querySelector(".role-cards").addEventListener("change", function () {
    updateCompanyField();
    showPart(0);
  });

  function showMessage(text, isError) {
    feedback.textContent = window.RoamlyI18n?.translate(text) || text;
    feedback.className = "auth-message" + (isError ? " is-error" : "");
    feedback.hidden = false;
  }

  function setMode(nextMode) {
    mode = nextMode;
    document.body.dataset.authMode = mode;
    window.clearInterval(resendTimer);
    updateCompanyField();
    var registering = mode === "register";
    var signingIn = mode === "login";
    const copy = {
      login: ['Welcome <span>back.</span>', "Sign in to pick up where your next great journey begins.", "Sign In"],
      register: ['Create your <span>account.</span>', "A few details now, and your next journey is closer.", "Create Account"],
      request: ['Sign in with a <span>code.</span>', "Enter your email and we will send you a 6-digit code. No password needed.", "Send code"],
      code: ['Check your <span>inbox.</span>', "Enter the 6-digit code from the latest email. It works for 10 minutes.", "Confirm code"],
      password: ['Choose a new <span>password.</span>', "Your application is approved. Choose a new password to continue.", "Save and continue"],
      status: ['<span>Your application</span>', "This is where your application stands now.", ""]
    }[mode];
    title.innerHTML = copy[0];
    intro.textContent = copy[1];
    submitLabel.textContent = copy[2];
    switchPrompt.textContent = signingIn ? "New to Roamly?" : registering ? "Already have an account?" : "";
    switchButton.textContent = signingIn ? "Create an account" : registering ? "Sign in" : "Back to sign in";
    form.querySelector(".auth-submit").hidden = mode === "status";
    email.closest("label").hidden = mode === "status" || mode === "password";
    passwordField.hidden = !signingIn && !registering && mode !== "password";
    form.querySelector("[data-password-label]").textContent = mode === "password" ? "New password" : "Password";
    codeField.hidden = mode !== "code";
    codeInput.required = mode === "code";
    codeInput.value = "";
    codeResend.hidden = mode !== "code" || !canResend;
    applicationLink.hidden = true;
    showSteps("", -1);
    loginOnly.forEach(function (element) { element.hidden = !signingIn; });
    registerOnly.forEach(function (element) { element.hidden = !registering; });
    fullName.required = registering;
    updateCompanyField();
    password.autocomplete = registering || mode === "password" ? "new-password" : "current-password";
    confirmPassword.autocomplete = "new-password";
    feedback.hidden = true;
    feedback.textContent = "";
    showPart(0);
  }

  function playTakeoff(onComplete) {
    var layer = routeLayer;
    var plane = takeoffPlane;
    var brand = document.querySelector(".auth-brand");
    function showArrival() {
      if (arrival && brand) {
        var brandBounds = brand.getBoundingClientRect();
        arrival.style.left = (brandBounds.left + brandBounds.width * .5) + "px";
        arrival.style.top = (brandBounds.bottom + 9) + "px";
        arrival.classList.add("is-visible");
        window.setTimeout(onComplete, 420);
      } else window.setTimeout(onComplete, 450);
    }
    if (!layer || !route || !plane || !film || !filmVideo || !brand || (window.matchMedia && window.matchMedia("(prefers-reduced-motion: reduce)").matches)) {
      showArrival();
      return;
    }

    var width = window.innerWidth;
    var height = window.innerHeight;
    layer.setAttribute("viewBox", "0 0 " + width + " " + height);
    layer.setAttribute("width", width);
    layer.setAttribute("height", height);
    var filmBounds = film.getBoundingClientRect();
    var brandBounds = brand.getBoundingClientRect();
    var sourceIsBelowViewport = filmBounds.top > height;
    var startX = sourceIsBelowViewport ? width * .78 : filmBounds.left + filmBounds.width * .78;
    var startY = sourceIsBelowViewport ? height * .87 : filmBounds.top + filmBounds.height * .88;
    var planeWidth = Math.min(220, Math.max(155, filmBounds.width * .19));
    var planeHeight = planeWidth * 150 / 280;
    plane.style.width = planeWidth + "px";
    plane.style.height = planeHeight + "px";
    plane.style.left = startX + "px";
    plane.style.top = startY + "px";
    var endX = brandBounds.left + brandBounds.width * .54;
    var endY = brandBounds.top + brandBounds.height * .46;
    var curve = "M " + startX + " " + startY + " C " + (startX - width * .08) + " " + (startY - height * .26) + ", " + (endX + width * .32) + " " + (endY + height * .64) + ", " + endX + " " + endY;
    route.setAttribute("d", curve);
    var routeLength = route.getTotalLength();
    route.style.strokeDasharray = "5 12";
    route.style.strokeDashoffset = "0";
    revealPath.setAttribute("d", curve);
    revealPath.style.strokeDasharray = "0 " + routeLength;
    revealPath.style.strokeDashoffset = "0";
    if (departure) { departure.setAttribute("cx", startX); departure.setAttribute("cy", startY); }
    var initialAngle = Math.atan2(-height * .26, -width * .08) * 180 / Math.PI - 180;
    plane.style.transform = "translate(-50%,-50%) perspective(900px) rotateX(16deg) rotateY(-8deg) rotate(" + initialAngle + "deg) scale(1)";
    document.body.classList.add("is-taking-off");

    var startTime = 0;
    var duration = 1450;
    function fly(timestamp) {
      if (!startTime) startTime = timestamp;
      var progress = Math.min((timestamp - startTime) / duration, 1);
      var eased = 1 - Math.pow(1 - progress, 3);
      var distance = routeLength * eased;
      var point = route.getPointAtLength(distance);
      var next = route.getPointAtLength(Math.min(distance + 3, routeLength));
      // The stylized aircraft's nose points left in its source frame.
      var angle = Math.atan2(next.y - point.y, next.x - point.x) * 180 / Math.PI - 180;
      var scale = 1 - eased * .58;
      plane.style.left = point.x + "px";
      plane.style.top = point.y + "px";
      plane.style.transform = "translate(-50%,-50%) perspective(900px) rotateX(" + (16 - eased * 8) + "deg) rotateY(" + (-8 + eased * 18) + "deg) rotate(" + angle + "deg) scale(" + scale + ")";
      revealPath.style.strokeDasharray = distance + " " + routeLength;
      if (progress < 1) window.requestAnimationFrame(fly);
      else showArrival();
    }
    window.requestAnimationFrame(fly);
  }

  function enter(role) {
    showMessage(mode === "register" ? "Your Roamly account is ready. Signing you in..." : "Welcome back. Your journey is ready.", false);
    form.querySelector(".auth-submit").disabled = true;
    var nextPage = new URLSearchParams(window.location.search).get("next");
    var destination = nextPage === "workflow-notifications" ? "/inbox/notifications"
      : role === "admin" ? "/admin/overview"
      : role === "supplier" ? "/supplier/overview"
      : role === "agency" ? "/agency"
      : role === "host" ? "/hosting/overview"
      : /^service-chat-[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}$/i.test(nextPage || "")
      ? "/inbox/service/" + nextPage.slice("service-chat-".length)
      : nextPage === "roamly-assistant" ? "/assistant"
      : nextPage === "community" ? "/community"
      : nextPage === "jordan-plan" ? "/jordan/plan/result"
      : nextPage === "resume-reservation" ? "/jordan/reserve/resume"
      : /^package-change-[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}$/i.test(nextPage || "")
      ? "/package-changes/start/" + nextPage.slice("package-change-".length)
      : nextPage === "trip-plan" ? "/jordan/plan"
      : "/";
    const finish = () => {
      window.clearTimeout(redirectFallback);
      window.location.href = destination;
    };
    const redirectFallback = window.setTimeout(finish, 2400);
    playTakeoff(finish);
  }

  switchButton.addEventListener("click", function () {
    password.value = "";
    confirmPassword.value = "";
    canResend = false;
    setMode(mode === "login" ? "register" : "login");
  });

  // The password stays in the form until the code is accepted, because a new account needs it to ask for another code.
  function openCode(role) {
    canResend = true;
    setMode("code");
    showSteps(role, 0);
    waitToResend();
    codeInput.focus();
  }

  function waitToResend() {
    let seconds = 60;
    const label = () => window.RoamlyI18n?.translate("Send a new code") || "Send a new code";
    const tick = () => {
      codeResend.disabled = seconds > 0;
      codeResend.textContent = seconds > 0 ? label() + " (" + seconds + ")" : "Send a new code";
      if (seconds-- <= 0) window.clearInterval(resendTimer);
    };
    window.clearInterval(resendTimer);
    resendTimer = window.setInterval(tick, 1000);
    tick();
  }

  function requestCode() {
    return send("/account/session/code/request", { email: email.value.trim().toLowerCase(), password: password.value || null });
  }

  codeStart.addEventListener("click", function () {
    password.value = "";
    setMode("request");
    email.focus();
  });
  codeResend.addEventListener("click", function () {
    codeResend.disabled = true;
    requestCode().then(function () {
      waitToResend();
      showMessage("We sent a new code. Use the latest email.", false);
    }).catch(function (error) {
      codeResend.disabled = false;
      showMessage(error.message, true);
    });
  });
  if (new URLSearchParams(location.search).get("step") === "code") setMode("code");
  const registrationRole = new URLSearchParams(location.search).get("register");
  if (["traveler", "agency", "supplier", "host"].includes(registrationRole)) {
    accountType.value = registrationRole;
    setMode("register");
    showPart(1);
  }
  document.querySelectorAll(".auth-password-toggle").forEach(function (toggle) {
    toggle.addEventListener("click", function () {
      var showing = password.type === "password";
      password.type = showing ? "text" : "password";
      toggle.setAttribute("aria-label", showing ? "Hide password" : "Show password");
      toggle.innerHTML = '<i class="fa-regular ' + (showing ? "fa-eye-slash" : "fa-eye") + '" aria-hidden="true"></i>';
      password.focus();
    });
  });

  form.addEventListener("submit", function (event) {
    event.preventDefault();
    var emailValue = email.value.trim().toLowerCase();
    var passwordValue = password.value;
    if (mode === "request" || mode === "code") {
      if (!email.validity.valid || !emailValue) { showMessage("Enter a valid email address.", true); return; }
      if (mode === "request") {
        submitAccount(requestCode, () => {
          openCode();
          showMessage("If this email has a confirmed Roamly account, the code is on its way. New account? Sign in with your password first.", false);
        });
        return;
      }
      // ٠-٩ from an Arabic keyboard are accepted too.
      if (!/^[0-9٠-٩]{6}$/.test(codeInput.value.trim())) { showMessage("Enter the 6-digit code from your email.", true); return; }
      const keep = form.elements.remember.checked;
      submitAccount(() => send("/account/session/code", { email: emailValue, code: codeInput.value.trim(), remember: keep }));
      return;
    }
    if (mode === "password") {
      if (passwordValue.length < 6 || passwordValue !== confirmPassword.value) { showMessage("Enter the new password twice, with at least 6 characters.", true); return; }
      const keep = form.elements.remember.checked;
      submitAccount(() => send("/account/session/new-password", { password: passwordValue, remember: keep }));
      return;
    }
    if (mode === "register") {
      if (!partIsReady()) return;
      if (part < partNames().length - 1) { showPart(part + 1, true); return; }
    }
    if (!email.validity.valid || !emailValue || passwordValue.length < 6) {
      showMessage("Enter a valid email address and your password.", true);
      return;
    }
    const registering = mode === "register";
    if (registering && !terms.checked) {
      showMessage("Agree to the terms to create your account.", true);
      return;
    }
    const remember = form.elements.remember.checked;
    submitAccount(() => registering ? send("/account/registration", registration(emailValue)) :
      send("/account/session", { email: emailValue, password: passwordValue, remember }));
  });

  // Sent as a form because a host can add photos. The other roles send only their own fields.
  function registration(emailValue) {
    const role = accountType.value, data = new FormData();
    const add = (name, value) => { if (value) data.append(name, value); };
    add("name", fullName.value.trim());
    add("email", emailValue);
    add("password", password.value);
    add("role", role);
    add("terms", String(terms.checked));
    add("language", document.documentElement.lang);
    if (role !== "traveler") add("phone", form.elements.phone.value.trim());
    if (role === "supplier" || role === "agency") {
      add("company", form.elements.company.value.trim());
      add("registration", form.elements[role === "agency" ? "agencyLicense" : "supplierRegistration"].value.trim());
    }
    if (role === "host") for (const [name, value] of new FormData(form)) if (name.startsWith("host.") && (typeof value === "string" || value.size)) data.append(name, value);
    return data;
  }

  const quickCards = [...document.querySelectorAll("[data-quick-role]")];
  quickCards.forEach((card) => card.addEventListener("click", () => {
    if (mode === "login") submitAccount(() => send("/account/session", { quickRole: card.dataset.quickRole }));
  }));

  function send(url, payload) {
    return fetch(url, {
      method: "POST",
      headers: { ...(payload instanceof FormData ? {} : { "Content-Type": "application/json" }), RequestVerificationToken: form.elements.__RequestVerificationToken.value },
      body: payload instanceof FormData ? payload : JSON.stringify(payload)
    }).then(async function (response) {
      const result = await response.json().catch(() => ({}));
      if (!response.ok) throw new Error(result.message || Object.values(result.errors || {}).flat().join(" ")
        || (response.status === 429 ? "Too many attempts. Wait a few minutes and try again." : "Check your account details and try again."));
      return result;
    });
  }

  function submitAccount(request, done) {
    const submitButton = form.querySelector(".auth-submit");
    if (submitButton.disabled) return;
    feedback.hidden = true;
    submitButton.disabled = true;
    quickCards.forEach(card => { card.disabled = true; });
    request().then(function (profile) {
      if (done) { done(); return; }
      if (profile.state === "verifyEmail") {
        const role = mode === "register" ? accountType.value : "";
        email.value = profile.email;
        openCode(role);
        showMessage("We sent a 6-digit code to your email.", false);
        return;
      }
      password.value = "";
      confirmPassword.value = "";
      if (profile.state === "pending" || profile.state === "rejected") {
        const rejected = profile.state === "rejected";
        setMode("status");
        if (!rejected) showSteps(profile.role, 1);
        applicationLink.hidden = !profile.canMessage;
        showMessage(rejected ? "Your application was declined." : "Your email is confirmed and your application is under review. We will email you the decision.", rejected);
        if (profile.note) {
          // The team wrote this note, so it stays exactly as written in both languages.
          const note = document.createElement("p");
          note.dataset.userContent = "";
          note.dir = "auto";
          note.textContent = profile.note;
          feedback.append(note);
        }
        return;
      }
      if (profile.state === "changePassword") {
        setMode("password");
        showSteps(profile.role, 2);
        password.focus();
        return;
      }
      if (profile.state === "subscriptionRequired") {
        window.location.href = "/subscriptions";
        return;
      }
      enter(profile.role);
    }).catch(function (error) {
      showMessage(error.message, true);
    }).finally(function () {
      if (!document.body.classList.contains("is-taking-off")) {
        submitButton.disabled = false;
        quickCards.forEach(card => { card.disabled = false; });
      }
    });
  }
}

/* Terms and privacy: mark the section being read */
function initTermsNavigation() {
  var toc = document.querySelector(".terms-toc");
  if (!toc) return;

  var links = Array.from(toc.querySelectorAll('a[href^="#"]'));
  var sections = links.map(function(link) {
    return document.getElementById(decodeURIComponent(link.hash.slice(1)));
  }).filter(Boolean);
  if (!sections.length) return;

  function setActive(sectionId) {
    links.forEach(function(link) {
      var active = link.hash === "#" + sectionId;
      link.classList.toggle("is-active", active);
      if (active) link.setAttribute("aria-current", "location");
      else link.removeAttribute("aria-current");
    });
  }

  links.forEach(function(link) {
    link.addEventListener("click", function(event) {
      var section = document.getElementById(decodeURIComponent(link.hash.slice(1)));
      if (!section) return;
      event.preventDefault();
      var reduceMotion = window.matchMedia && window.matchMedia("(prefers-reduced-motion: reduce)").matches;
      section.scrollIntoView({ behavior: reduceMotion ? "auto" : "smooth", block: "start" });
      history.replaceState(null, "", link.hash);
      setActive(section.id);
    });
  });

  if ("IntersectionObserver" in window) {
    var observer = new IntersectionObserver(function(entries) {
      var visible = entries.filter(function(entry) { return entry.isIntersecting; });
      if (!visible.length) return;
      visible.sort(function(a, b) { return a.boundingClientRect.top - b.boundingClientRect.top; });
      setActive(visible[0].target.id);
    }, { rootMargin: "-18% 0px -68% 0px", threshold: 0 });
    sections.forEach(function(section) { observer.observe(section); });
  }

  var initialSection = location.hash && document.getElementById(decodeURIComponent(location.hash.slice(1)));
  setActive(initialSection && sections.indexOf(initialSection) !== -1 ? initialSection.id : sections[0].id);
}

initMenu();
initUserMenu();
initFlightJourney();
initSignInJourney();
initTermsNavigation();

/* The floating assistant for travelers */
if (!document.body.classList.contains("no-concierge") && !document.querySelector('script[src$="/concierge.js"]')) {
  const conciergeScript = document.createElement("script");
  conciergeScript.src = "/shared/js/concierge.js";
  document.head.appendChild(conciergeScript);
}
