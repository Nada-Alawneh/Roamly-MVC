(() => {
  "use strict";
  const id = new URLSearchParams(location.search).get("order");
  if (!id) return;
  const P = window.RoamlyPlatform, orders = window.RoamlyOrderPayments;
  const host = document.getElementById("payment-content");
  host.classList.add("order-checkout");
  const tr = (en, ar) => window.RoamlyI18n?.language === "ar" ? ar : en;
  function add(parent, tag, text, className) {
    const node = document.createElement(tag);
    node.textContent = text;
    if (className) node.className = className;
    parent.append(node);
    return node;
  }
  function link(text, href) { add(host, "a", text, "rx-button").href = href; }
  function render() {
    host.replaceChildren();
    const order = orders.visible(id);
    if (!P.account()) {
      add(host, "p", tr("Sign in to open your payment.", "سجّل دخولك عشان تفتح صفحة الدفع."));
      link(tr("Sign in", "سجّل الدخول"), "sign-in.html?next=" + encodeURIComponent("payment.html?order=" + id));
      return;
    }
    if (!order) {
      add(host, "p", tr("This payment is unavailable for your account.", "هاي الدفعة غير متاحة لحسابك."));
      return;
    }
    add(host, "h2", order.title);
    const money = (cents) => new Intl.NumberFormat(document.documentElement.lang, {style:"currency",currency:order.currency}).format(cents / 100);
    add(host, "p", tr("Booking total ", "إجمالي الحجز ") + money(order.terms.totalCents), "order-total");
    add(host, "p", tr("Payment preview. No charge is made.", "هاي معاينة للدفع بدون خصم مبلغ."), "rx-notice");
    if (order.confirmed) {
      add(host, "p", tr("Payment complete. Your booking is confirmed.", "اكتمل الدفع وتأكد الحجز."));
      if (order.owner === P.email()) link(tr("View booking", "اعرض الحجز"), order.kind === "agency" ? "../agencyDashboard/packages.html#requests" : "adventure-marketplace.html?view=chats&booking=" + encodeURIComponent(id));
      return;
    }
    const feedback = document.createElement("p");
    feedback.setAttribute("role", "status");
    if (order.owner === P.email() && !order.paidBy.length) {
      const form = add(host, "form", "", "rx-form");
      const full = add(form, "button", tr("Pay in full", "ادفع كامل"), "rx-button");
      full.type = "button";
      full.onclick = () => run(() => { orders.configure(id, []); orders.pay(id); });
      const friends = P.friends();
      if (order.count > 1 && friends.length >= order.count - 1) {
        const options = add(form, "fieldset", "", "order-friends");
        add(options, "legend", tr("Split with Roamly friends", "قسّم الدفع مع أصدقاء روملي"));
        const inputs = friends.map((friend) => {
          const label = add(options, "label", "");
          const input = add(label, "input", "");
          input.type = "checkbox";
          input.value = friend;
          label.append(" " + friend);
          return input;
        });
        add(form, "button", tr("Set up split payment", "جهّز الدفع المقسّم"), "rx-button");
        form.onsubmit = (event) => {
          event.preventDefault();
          run(() => orders.configure(id, inputs.filter((input) => input.checked).map((input) => input.value)));
        };
      } else if (order.count > 1) {
        add(host, "p", tr("Add a Roamly friend for each other traveler to split the payment.", "أضف صديق على روملي لكل مسافر معك حتى تقسّم الدفع."));
        link(tr("Manage friends", "إدارة الأصدقاء"), "profile.html?view=friends");
      }
    }
    if (order.recipients?.length > 1) {
      const index = order.recipients.indexOf(P.email());
      add(host, "p", order.paidBy.length + " / " + order.recipients.length + tr(" shares paid", " حصص مدفوعة"));
      if (index >= 0 && !order.paidBy.includes(index)) {
        add(host, "button", tr("Pay my share ", "ادفع حصتي ") + money(orders.share(order, index)), "rx-button").onclick = () => run(() => orders.pay(id));
      }
      if (order.owner === P.email()) {
        const label = add(host, "label", tr("Share this link with the selected travelers", "شارك الرابط مع المسافرين اللي اخترتهم"));
        const field = add(label, "input", "", "rx-input");
        field.readOnly = true;
        field.value = location.href;
        field.onclick = () => field.select();
      }
    }
    host.append(feedback);
    async function run(action) {
      const controls = [...host.querySelectorAll("button")];
      controls.forEach((button) => { button.disabled = true; });
      try {
        if (navigator.locks) await navigator.locks.request("roamly-order-payments", action);
        else action();
        render();
      } catch (error) {
        feedback.textContent = error.message;
        controls.forEach((button) => { button.disabled = false; });
      }
    }
  }
  window.addEventListener("storage", render);
  document.addEventListener("roamly:languagechange", render);
  render();
})();
