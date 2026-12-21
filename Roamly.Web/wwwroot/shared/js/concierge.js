function initFloatingAIChat() {
  // Keep the global concierge off the sign-in/register screen.
  if (document.body.classList.contains("auth-page")) {
    return;
  }

  if (document.getElementById("roamlyAiWidget") !== null) {
    return;
  }

  var widget = document.createElement("div");
  widget.className = "roamly-ai-widget";
  widget.id = "roamlyAiWidget";

  widget.innerHTML =
    '<div class="roamly-ai-popup" id="roamlyAiPopup" role="dialog" aria-label="Roamly AI Concierge Chat">' +
      '<div class="roamly-ai-header" id="roamlyAiDragHeader">' +
        '<div class="roamly-ai-header__info">' +
          '<div class="roamly-ai-header__avatar" aria-hidden="true">AI</div>' +
          '<div>' +
            '<p class="roamly-ai-header__eyebrow">Roamly travel assistant</p>' +
            '<h3 class="roamly-ai-header__title">Roamly AI Concierge</h3>' +
          '</div>' +
        '</div>' +
        '<button type="button" class="roamly-ai-close" id="roamlyAiClose" aria-label="Close chat">' +
          '<span aria-hidden="true">×</span>' +
        '</button>' +
      '</div>' +
      '<div class="roamly-ai-messages" id="roamlyAiMessages" aria-live="polite">' +
        '<p class="roamly-ai-bubble">Welcome to Roamly. Ask me about planning a trip, exploring destinations, or using the site.</p>' +
      '</div>' +
      '<div class="roamly-ai-chips">' +
        '<button type="button" class="roamly-ai-chip" data-prompt="How do I use my workspace" data-prompt-ar="كيف أستخدم لوحة حسابي">Workspace help</button>' +
        '<button type="button" class="roamly-ai-chip" data-prompt="How can I change my itinerary?" data-prompt-ar="كيف أعدّل خطتي">Edit an itinerary</button>' +
        '<button type="button" class="roamly-ai-chip" data-prompt="Where can I ask about cancellations?" data-prompt-ar="وين بقدر أسأل عن الإلغاء">Cancellation help</button>' +
      '</div>' +
      '<form class="roamly-ai-form" id="roamlyAiForm">' +
        '<input type="text" class="roamly-ai-input" id="roamlyAiInput" aria-label="Ask Roamly..." placeholder="Ask Roamly..." autocomplete="off" maxlength="700" required>' +
        '<button type="submit" class="roamly-ai-send">Send</button>' +
      '</form>' +
    '</div>' +
    '<button type="button" class="roamly-ai-Launcher" id="roamlyAiLauncher" aria-label="Open Roamly AI Concierge">' +
      '<svg viewBox="0 0 64 64" fill="none" xmlns="http://www.w3.org/2000/svg">' +
        '<line x1="32" y1="5" x2="32" y2="13" stroke="#fbbf24" stroke-width="2.5" stroke-linecap="round"/>' +
        '<circle cx="32" cy="4.5" r="3" fill="#38bdf8"/>' +
        '<path d="M16 21C16 14.5 23 11 32 11C41 11 48 14.5 48 21H16Z" fill="#f8fafc" stroke="#fbbf24" stroke-width="2"/>' +
        '<path d="M13 21H51" stroke="#fbbf24" stroke-width="3" stroke-linecap="round"/>' +
        '<circle cx="32" cy="16.5" r="2.3" fill="#f59e0b"/>' +
        '<rect x="14" y="21" width="36" height="27" rx="12" fill="#0f172a" stroke="#e2e8f0" stroke-width="2"/>' +
        '<rect x="19" y="26" width="26" height="14" rx="7" fill="#1e293b" stroke="#38bdf8" stroke-width="1.5"/>' +
        '<circle class="roamly-bot-eye" cx="26.5" cy="33" r="3" fill="#38bdf8"/>' +
        '<circle class="roamly-bot-eye" cx="37.5" cy="33" r="3" fill="#38bdf8"/>' +
        '<path d="M28 43.5C29.5 45 34.5 45 36 43.5" stroke="#fbbf24" stroke-width="2" stroke-linecap="round"/>' +
        '<path d="M49 46L58 41L54 52L51.5 48.5L49 46Z" fill="#fbbf24"/>' +
      '</svg>' +
    '</button>' +
    '<div class="roamly-ai-tooltip"><span>Roamly AI</span></div>';
  document.body.appendChild(widget);

  var launcher = document.getElementById("roamlyAiLauncher");
  var dragHeader = document.getElementById("roamlyAiDragHeader");
  var closeBtn = document.getElementById("roamlyAiClose");
  var form = document.getElementById("roamlyAiForm");
  var input = document.getElementById("roamlyAiInput");
  var messages = document.getElementById("roamlyAiMessages");
  var chips = widget.querySelectorAll(".roamly-ai-chip");

  var isDragging = false;
  var movedDuringDrag = false;
  var startX = 0;
  var startY = 0;

  var savedPos = sessionStorage.getItem("roamlyBotPos");
  if (savedPos !== null) {
    try {
      var parsed = JSON.parse(savedPos);
      applyPosition(parsed.left, parsed.top);
    } catch (err) {
      applyPosition(28, window.innerHeight - 90);
    }
  } else {
    applyPosition(28, window.innerHeight - 90);
  }

  function applyPosition(leftPos, topPos) {
    var maxLeft = window.innerWidth - 76;
    var maxTop = window.innerHeight - 76;
    var clampedLeft = Math.max(14, Math.min(maxLeft, leftPos));
    var clampedTop = Math.max(14, Math.min(maxTop, topPos));

    widget.style.left = clampedLeft + "px";
    widget.style.top = clampedTop + "px";
    widget.style.bottom = "auto";
    widget.style.right = "auto";

    if (clampedLeft > window.innerWidth * 0.52) {
      widget.classList.add("align-right");
    } else {
      widget.classList.remove("align-right");
    }

    if (clampedTop < window.innerHeight * 0.55) {
      widget.classList.add("open-down");
    } else {
      widget.classList.remove("open-down");
    }
  }

  function startDrag(e) {
    if (window.matchMedia("(max-width: 600px)").matches || e.target.closest("#roamlyAiClose") !== null) return;
    isDragging = true;
    movedDuringDrag = false;

    var clientX = e.touches ? e.touches[0].clientX : e.clientX;
    var clientY = e.touches ? e.touches[0].clientY : e.clientY;
    var rect = widget.getBoundingClientRect();

    startX = clientX;
    startY = clientY;
  }

  function onDrag(e) {
    if (!isDragging) { return; }
    var clientX = e.touches ? e.touches[0].clientX : e.clientX;
    var clientY = e.touches ? e.touches[0].clientY : e.clientY;
    var dx = clientX - startX;
    var dy = clientY - startY;

    if (Math.abs(dx) > 5 || Math.abs(dy) > 5) {
      movedDuringDrag = true;
      widget.classList.add("is-dragging");
      var rect = widget.getBoundingClientRect();
      applyPosition(rect.left + dx, rect.top + dy);
      startX = clientX;
      startY = clientY;
    }
  }

  function stopDrag() {
    if (!isDragging) { return; }
    isDragging = false;
    widget.classList.remove("is-dragging");

    if (movedDuringDrag) {
      var rect = widget.getBoundingClientRect();
      sessionStorage.setItem("roamlyBotPos", JSON.stringify({ left: rect.left, top: rect.top }));
    }
  }

  launcher.addEventListener("mousedown", startDrag);
  launcher.addEventListener("touchstart", startDrag, { passive: true });
  dragHeader.addEventListener("mousedown", startDrag);
  dragHeader.addEventListener("touchstart", startDrag, { passive: true });

  window.addEventListener("mousemove", onDrag);
  window.addEventListener("touchmove", onDrag, { passive: true });
  window.addEventListener("mouseup", stopDrag);
  window.addEventListener("touchend", stopDrag);

  launcher.addEventListener("click", function () {
    if (movedDuringDrag) {
      movedDuringDrag = false;
      return;
    }
    widget.classList.toggle("is-open");
    if (widget.classList.contains("is-open")) {
      setTimeout(function () { input.focus(); }, 180);
    }
  });

  closeBtn.addEventListener("click", function () {
    launcher.focus();
    widget.classList.remove("is-open");
  });

  widget.addEventListener("keydown", function (event) {
    if (event.key === "Escape" && widget.classList.contains("is-open")) closeBtn.click();
  });
  var conciergeBusy = false;
  const previousQuestions = { ar:"", en:"" };
  const language = () => document.documentElement.lang === "ar" ? "ar" : "en";
  const updateHistory = () => {
    messages.querySelectorAll("[data-chat-language]").forEach(bubble => {
      bubble.hidden = bubble.dataset.chatLanguage !== language();
    });
    messages.scrollTop = messages.scrollHeight;
  };
  document.addEventListener("roamly:languagechange", updateHistory);
  async function sendUserMessage(text) {
    if (!text || text.length > 700 || conciergeBusy) return;
    conciergeBusy = true;
    const requestedLanguage = language();
    const submitButton = form.querySelector("button[type=submit]");
    submitButton.disabled = true;
    const translate = (value) => window.RoamlyI18n?.translate(value) || value;
    const userBubble = document.createElement("p");
    userBubble.className = "roamly-ai-bubble roamly-ai-bubble--me";
    userBubble.dataset.chatLanguage = requestedLanguage;
    userBubble.dataset.userContent = "";
    userBubble.dir = "auto";
    userBubble.textContent = text;
    messages.appendChild(userBubble);

    const botBubble = document.createElement("p");
    botBubble.className = "roamly-ai-bubble";
    botBubble.dataset.chatLanguage = requestedLanguage;
    botBubble.dataset.userContent = "";
    botBubble.textContent = translate("Preparing your suggestion…");
    messages.appendChild(botBubble);
    messages.scrollTop = messages.scrollHeight;
    try {
      const session = await fetch("/assistant/concierge-token", { cache: "no-store" });
      if (session.redirected || session.status === 401 || session.status === 403) {
        botBubble.textContent = "";
        const link = document.createElement("a");
        link.href = "/travelerDashboard/sign-in.html?next=roamly-assistant";
        link.textContent = requestedLanguage === "ar" ? "سجّل الدخول إلى روملي" : "Sign in to Roamly";
        botBubble.appendChild(link);
        return;
      }
      if (!session.ok) throw new Error("Assistant unavailable");
      const { token } = await session.json();
      const data = new URLSearchParams({ question: text, previousQuestion: previousQuestions[requestedLanguage], language: requestedLanguage });
      const reply = await fetch("/assistant/concierge", { method: "POST", body: data, headers: { RequestVerificationToken: token } });
      if (!reply.ok) {
        if (reply.status === 429) {
          botBubble.textContent = requestedLanguage === "ar" ? "وصلنا للحد المؤقت للطلبات. جرّب بعد شوي." : "Too many requests. Please try again shortly.";
          return;
        }
        throw new Error("Assistant unavailable");
      }
      botBubble.dataset.userContent = "";
      botBubble.dir = "auto";
      botBubble.textContent = (await reply.json()).answer;
      previousQuestions[requestedLanguage] = text;
    } catch (error) {
      botBubble.textContent = requestedLanguage === "ar" ? "مساعد روملي مش متاح هسا. بتقدر تكمّل يدويًا." : "The AI assistant is unavailable. You can continue manually.";
    } finally {
      conciergeBusy = false;
      submitButton.disabled = false;
      messages.scrollTop = messages.scrollHeight;
    }
  }

  form.addEventListener("submit", function (e) {
    e.preventDefault();
    var text = input.value.trim();
    if (text === "") { return; }
    input.value = "";
    sendUserMessage(text);
  });

  for (var c = 0; c < chips.length; c++) {
    chips[c].addEventListener("click", function () {
      const promptText = language() === "ar" ? this.dataset.promptAr : this.dataset.prompt;
      sendUserMessage(promptText);
    });
  }
}

initFloatingAIChat();
