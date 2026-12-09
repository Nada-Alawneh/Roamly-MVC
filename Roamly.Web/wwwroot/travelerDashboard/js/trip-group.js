(function () {
  "use strict";
  const platform = window.RoamlyPlatform;
  const group = document.querySelector("[data-trip-group]");
  const main = document.querySelector("main");
  const friendsView = new URLSearchParams(location.search).get("view") === "friends" && document.body.hasAttribute("data-profile-page");
  if (!platform || (!group && !friendsView)) return;

  const tr = (en, ar) => document.documentElement.lang === "ar" ? ar : en;
  const contactsKey = () => "roamlyFriends:" + platform.email();
  const threadsKey = "roamlyFriendMessages";
  let selectedFriend;
  let threadFilter = "all";
  const inboxKey = "roamlyTripInvitations";
  const node = (tag, value, className) => {
    const element = document.createElement(tag);
    if (value) element.textContent = value;
    if (className) element.className = className;
    return element;
  };
  function action(value, callback, primary = false) {
    const button = node("button", value, "btn " + (primary ? "btn--primary" : "btn--soft"));
    button.type = "button";
    button.addEventListener("click", callback);
    return button;
  }
  function link(value, href) {
    const element = node("a", value, "btn btn--soft");
    element.href = href;
    return element;
  }
  function addEmailForm(label, submit, onAdd) {
    const form = node("form", "", "trip-contact-form");
    const field = node("label", label, "field");
    const input = node("input", "", "input");
    input.type = "email";
    input.required = true;
    input.maxLength = 254;
    input.autocomplete = "off";
    const button = node("button", submit, "btn btn--primary");
    button.type = "submit";
    field.append(input);
    form.append(field, button);
    form.addEventListener("submit", (event) => {
      event.preventDefault();
      if (onAdd(platform.normalizeEmail(input.value))) input.value = "";
    });
    return form;
  }
  const emailLabel = () => tr("Email address", "البريد الإلكتروني");
  const groupNotice = () => tr("Invitations and recorded payments are available to accounts in this browser.",
    "الدعوات والدفعات المسجّلة بتظهر للحسابات بنفس المتصفح.");
  let currentTrip;
  let groupId;
  let groupEmail;
  let friendsHost;
  if (friendsView) {
    friendsHost = node("section", "", "container friends-page");
    for (const child of main.children) child.hidden = true;
    main.classList.add("friends-mode");
    main.append(friendsHost);
  }

  function itinerary() {
    const days = [...document.querySelectorAll("[data-day-list] .day-card")].map((day, index) => ({
      title: tr("Day ", "اليوم ") + (index + 1) + " · " + day.querySelector(".day-card__title").textContent,
      activities: [
        ...Array.from(day.querySelectorAll(".timeline__item"), (item) =>
          Array.from(item.querySelectorAll(".timeline__time, .timeline__title > span, .timeline__text"),
            (part) => part.textContent.trim()).filter(Boolean).join(" · ")),
        ...Array.from(day.querySelectorAll("[data-day-experience-name]"), (activity) => activity.textContent.trim()),
      ],
    }));
    return {
      route: (currentTrip.stops?.map(({ destination }) => destination) || [currentTrip.destination]).join(" → "),
      date: currentTrip.date,
      arrangements: [
        ...Array.from(document.querySelectorAll(".planner-journey-legs li"), (row) =>
          [...row.querySelectorAll("strong, span")].map((part) => part.textContent.trim()).join(" · ")),
        ...(currentTrip.stays || []).map((stay) => stay.destination + " · " + tr(stay.name, stay.nameAr || stay.name)),
        ...(currentTrip.rides || []).map((ride) => ride.destination + " · " + tr(ride.title, ride.titleAr || ride.title)),
      ],
      days,
    };
  }

  window.RoamlyTripGroup = { snapshot: () => currentTrip ? itinerary() : undefined };

  function renderGroup(message = "") {
    if (!currentTrip) return;
    const trip = currentTrip;
    const email = platform.email();
    groupId = trip.id;
    groupEmail = email;
    group.replaceChildren();
    if (!platform.account()) {
      group.append(node("p", tr("Sign in to invite travel companions.", "سجّلي دخولك عشان تدعي رفقاء السفر.")),
        link(tr("Sign in", "سجّلي الدخول"), "sign-in.html?next=ai-planner.html"));
      return;
    }
    const friends = platform.friends();
    const status = node("p", message, "trip-group-status");
    status.setAttribute("role", "status");
    group.append(node("p", tr("Choose friends to share the plan and ask for their vote.",
      "اختاري أصحابك حتى يشوفوا الخطة ويصوّتوا عليها.")));
    const friendsList = node("div", "", "trip-share-friends");
    if (!friends.length) group.append(node("p", tr("Add someone to My Friends to share this trip.",
      "أضيفي حدا لقائمة أصدقائي حتى تشاركي الخطة معه.")));
    for (const address of friends) {
      const field = node("label");
      const checkbox = node("input");
      checkbox.type = "checkbox";
      checkbox.value = address;
      field.append(checkbox, node("bdi", address));
      friendsList.append(field);
    }
    if (friends.length) {
      const picker = node("details", "", "trip-invite");
      const caption = node("summary", tr("Choose friends", "اختاري أصدقاء"));
      friendsList.addEventListener("change", () => {
        const count = friendsList.querySelectorAll("input:checked").length;
        caption.textContent = count ? count + tr(" selected", " مختارين") : tr("Choose friends", "اختاري أصدقاء");
      });
      picker.append(caption, friendsList);
      group.append(picker);
    }
    const tools = node("div", "", "trip-group-actions");
    const invite = action(tr("Share plan", "شاركي الخطة"), () => {
      if (platform.email() !== email) return;
      const plan = itinerary();
      const entries = platform.read(inboxKey, []);
      for (const { value: member } of friendsList.querySelectorAll("input:checked")) {
        const id = [email, trip.id, member].join("|");
        const existing = entries.findIndex((entry) => entry.id === id);
        const entry = { ...entries[existing], id, from: email, to: member, ...plan };
        if (existing >= 0) entries[existing] = entry;
        else entries.push(entry);
      }
      try {
        platform.write(inboxKey, entries);
        status.textContent = tr("Invitation saved in Roamly for your selected friends.", "تم حفظ الدعوة لأصدقائك المختارين داخل روملي.");
      } catch {
        status.textContent = tr("Could not save the invitations.", "تعذّر حفظ الدعوات.");
      }
    }, true);
    invite.disabled = true;
    friendsList.addEventListener("change", () => { invite.disabled = !friendsList.querySelector("input:checked"); });
    if (friends.length) tools.append(invite);
    tools.append(link(tr("My Friends", "أصدقائي"), "profile.html?view=friends"));
    group.append(tools, status);
  }

  function renderFriends(message = "") {
    const email = platform.email();
    friendsHost.replaceChildren(node("h1", tr("My friends", "أصدقائي")));
    if (!platform.account()) {
      friendsHost.append(link(tr("Sign in to view your friends and invitations", "سجّلي الدخول لعرض أصدقائك ودعواتك"),
        "sign-in.html?next=" + encodeURIComponent("profile.html?view=friends")));
      return;
    }
    const status = node("p", message, "trip-group-status");
    status.setAttribute("role", "status");
    const contacts = platform.read(contactsKey(), []);
    const list = node("ul", "", "trip-member-list");
    const contactsCard = node("section", "", "card trip-group-content");
    contactsCard.append(node("h2", tr("Friends", "الأصدقاء")));
    function save(next) {
      try {
        platform.write(contactsKey(), next);
        renderFriends();
        return true;
      } catch {
        status.textContent = tr("Could not update your friends.", "تعذّر تحديث قائمة الأصدقاء.");
        return false;
      }
    }
    const addFriend = node("details", "", "trip-invite");
    addFriend.append(node("summary", tr("Add friend", "أضيفي صديق")), addEmailForm(emailLabel(), tr("Save friend", "احفظي صديق"), (address) => {
      if (!platform.validEmail(address) || address === email || contacts.includes(address)) {
        status.textContent = tr("Enter a different email address.", "أدخلي إيميل مختلف عن الموجودين.");
        return false;
      }
      return save([...contacts, address]);
    }), status);
    const messages = platform.read(threadsKey, []);
    const allInvites = platform.read(inboxKey, []);
    const received = allInvites.filter((entry) => entry.to === email);
    const incoming = messages.filter((entry) => entry.to === email).map((entry) => entry.from);
    const pending = platform.read("roamly-market-requests", []).filter((row) =>
      row.bookingGroupId && row.packagePayment?.recipientEmails?.includes(email) && row.payment?.mode === "split");
    const people = [...new Set([...contacts, ...incoming, ...received.map((entry) => entry.from), ...pending.flatMap((row) => row.packagePayment.recipientEmails.filter((address, index) => row.travelerEmail === email ? index > 0 : index === 0))])];
    if (!people.includes(selectedFriend)) selectedFriend = people[0];
    const chat = node("section", "", "card trip-group-content friend-chat");
    const thread = node("div", "", "friend-chat-messages");
    const accounts = platform.read("roamlyLocalAccounts", []);
    const profileFor = (address) => platform.read("roamlyUserProfile:" + address, {});
    const nameFor = (address) => profileFor(address).fullName || accounts.find((account) => account.email === address)?.name || address;
    for (const address of people) {
      const item = node("li");
      const open = action(nameFor(address), () => { selectedFriend = address; threadFilter = "all"; renderFriends(); friendsHost.querySelector(".friend-chat h2").focus(); });
      const avatar = node("span", nameFor(address).slice(0, 1).toUpperCase(), "friend-avatar");
      avatar.setAttribute("aria-hidden", "true");
      const photo = profileFor(address).avatar;
      if (/^data:image\/(?:jpeg|png|webp);base64,/i.test(photo || "")) {
        const image = node("img");
        image.src = photo;
        image.alt = "";
        avatar.replaceChildren(image);
      }
      open.prepend(avatar);
      open.setAttribute("aria-pressed", String(address === selectedFriend));
      item.append(open);
      list.append(item);
    }
    contactsCard.append(list, addFriend);
    if (contacts.includes(selectedFriend)) contactsCard.append(action(tr("Remove selected friend", "إزالة الصديق المختار"),
      () => save(contacts.filter((address) => address !== selectedFriend))));
    const chatTitle = node("h2", selectedFriend ? nameFor(selectedFriend) : tr("Choose a friend to chat", "اختاري صديق للمحادثة"));
    chatTitle.tabIndex = -1;
    chat.append(chatTitle, thread);
    if (selectedFriend) {
      const friend = selectedFriend;
      const plans = allInvites.filter((entry) => !entry.hiddenFor?.includes(email) &&
        ((entry.from === friend && entry.to === email) || (entry.from === email && entry.to === friend)));
      const payments = [...new Map(pending.filter((row) =>
        row.travelerEmail === friend || (row.travelerEmail === email && row.packagePayment.recipientEmails.includes(friend)))
        .map((row) => [row.bookingGroupId, row])).values()];
      const orders = window.RoamlyOrderPayments?.between(friend) || [];
      const filters = node("div", "", "trip-group-actions friend-chat-filters");
      for (const [key, label] of [["all", tr("Conversation", "المحادثة")],
        ["plans", tr("Plans", "الخطط") + " · " + plans.length],
        ["payments", tr("Payment invites", "دعوات الدفع") + " · " + (payments.length + orders.length)]]) {
        const button = action(label, () => { threadFilter = key; renderFriends(); });
        button.setAttribute("aria-pressed", String(threadFilter === key));
        filters.append(button);
      }
      thread.before(filters);
      if (threadFilter === "all") for (const entry of messages.filter((entry) => !entry.hiddenFor?.includes(email) && (
        (entry.from === email && entry.to === friend) || (entry.from === friend && entry.to === email)))) {
        const bubble = node("div", "", entry.from === email ? "friend-message is-mine" : "friend-message");
        bubble.append(node("p", entry.text));
        if (entry.id) {
          const menu = node("details", "", "friend-message-menu");
          menu.append(node("summary", "⋯"), action(tr("Delete for me", "احذفي عندي"), () => {
            if (platform.email() !== email) return;
            platform.write(threadsKey, platform.read(threadsKey, []).map((message) => message.id === entry.id ?
              { ...message, hiddenFor: [...new Set([...(message.hiddenFor || []), email])] } : message));
            renderFriends();
          }));
          menu.firstElementChild.setAttribute("aria-label", tr("Message options", "خيارات الرسالة"));
          bubble.append(menu);
        }
        thread.append(bubble);
      }
      if (threadFilter !== "payments") for (const trip of plans) thread.append(invitationCard(trip, trip.to === email));
      if (threadFilter !== "plans") for (const booking of payments) {
        const payment = booking.packagePayment;
        const outgoing = booking.travelerEmail === email;
        const index = payment.recipientEmails.indexOf(outgoing ? friend : email);
        const response = payment.shareResponses?.[index];
        const recorded = booking.payment.paidShares?.includes(index);
        const amount = new Intl.NumberFormat(undefined, { style: "currency", currency: "USD" }).format(payment.sharesCents[index] / 100);
        const card = node("div", "", "trip-payment-entry");
        card.append(node("strong", booking.tripContext?.destination || tr("Trip", "رحلة")),
          node("p", (outgoing ? tr("Requested share", "الحصة المطلوبة") : tr("Your share", "حصتك")) + " · " + amount));
        if (recorded) card.append(node("small", tr("Recorded", "تم تسجيلها")));
        else if (response?.declined) card.append(node("small", tr("Declined", "مرفوضة")));
        else if (Number.isInteger(response?.proposedCents)) card.append(node("small", tr("Proposed amount", "المبلغ المقترح") + " · " +
          new Intl.NumberFormat(undefined, { style: "currency", currency: "USD" }).format(response.proposedCents / 100)));
        card.append(link(outgoing ? tr("Review receipt", "راجعي الإيصال") : tr("View plan and share", "اعرضي الخطة وحصتك"),
          "payment.html?group=" + encodeURIComponent(booking.bookingGroupId) + (outgoing ? "" : "&share=" + index)));
        thread.append(card);
      }
      if (threadFilter !== "plans") for (const order of orders) {
        const outgoing = order.owner === email;
        const index = order.recipients.indexOf(outgoing ? friend : email);
        const amount = new Intl.NumberFormat(undefined, {style:"currency", currency:order.currency})
          .format(window.RoamlyOrderPayments.share(order, index) / 100);
        const card = node("div", "", "trip-payment-entry");
        card.append(node("strong", order.title),
          node("p", (outgoing ? tr("Requested share", "الحصة المطلوبة") : tr("Your share", "حصتك")) + " · " + amount),
          node("small", order.paidBy.includes(index) ? tr("Recorded", "تم تسجيلها") : tr("Awaiting payment", "بانتظار الدفع")),
          link(tr("Open payment", "افتح الدفع"), "payment.html?order=" + encodeURIComponent(order.id)));
        thread.append(card);
      }
      if (!thread.children.length) thread.append(node("p", tr("Nothing here yet.", "لسه ما في شي هون.")));
      const compose = node("form", "", "friend-chat-compose");
      const input = node("input", "", "input");
      input.maxLength = 2000;
      input.required = true;
      input.setAttribute("aria-label", tr("Message", "رسالة"));
      const send = node("button", tr("Send", "أرسلي"), "btn btn--primary");
      compose.append(input, send);
      compose.addEventListener("submit", (event) => {
        event.preventDefault();
        const text = input.value.trim();
        if (!text || platform.email() !== email) return;
        platform.write(threadsKey, [...platform.read(threadsKey, []), { id: crypto.randomUUID(), from: email, to: friend, text }]);
        renderFriends();
        friendsHost.querySelector(".friend-chat-compose input").focus();
      });
      if (threadFilter === "all") chat.append(compose);
    }
    const workspace = node("div", "", "friends-workspace");
    workspace.append(contactsCard, chat);
    function invitationCard(trip, canVote) {
      const details = node("details", "", "trip-invite");
      details.append(node("summary", trip.route + " · " + trip.date), node("p", tr("Shared by ", "مشاركة من ") + trip.from));
      let opened = false;
      details.addEventListener("toggle", () => {
        if (!details.open || opened) return;
        opened = true;
        details.querySelector("summary").after(window.RoamlySharedPlan.render(trip, trip.id));
      });
      details.append(action(tr("Hide invitation for me", "أخفي الدعوة عندي"), () => {
        if (platform.email() !== email) return;
        platform.write(inboxKey, platform.read(inboxKey, []).map((entry) => entry.id === trip.id ?
          { ...entry, hiddenFor: [...new Set([...(entry.hiddenFor || []), email])] } : entry));
        renderFriends();
      }));
      const vote = node("div", "", "trip-group-actions");
      for (const [value, label] of [["yes", tr("Looks good", "الخطة عجبتني")], ["revise", tr("Suggest changes", "بدها تعديل")]]) {
        if (!canVote) continue;
        const button = action(label, () => {
          if (platform.email() !== trip.to) return;
          platform.write(inboxKey, platform.read(inboxKey, []).map((entry) =>
            entry.id === trip.id && entry.to === email ? { ...entry, vote: value } : entry));
          renderFriends();
        });
        button.setAttribute("aria-pressed", String(trip.vote === value));
        vote.append(button);
      }
      if (canVote) details.append(vote);
      else if (trip.vote) details.append(node("p", trip.vote === "yes" ? tr("Looks good", "الخطة عجبتني") : tr("Suggest changes", "بدها تعديل")));
      return details;
    }
    friendsHost.append(workspace);
  }

  if (group) {
    document.querySelector("[data-open-trip-group]").addEventListener("click", () => { group.closest("details").open = true; });
    window.addEventListener("roamly:routemapupdate", ({ detail }) => {
      currentTrip = detail;
      if (groupId !== detail.id || groupEmail !== platform.email()) renderGroup();
    });
  }
  if (friendsView) renderFriends();
  document.addEventListener("roamly:languagechange", () => { if (group) renderGroup(); if (friendsView) renderFriends(); });
  window.addEventListener("storage", (event) => {
    if (friendsView && [inboxKey, contactsKey(), threadsKey, "roamly-market-requests", "roamlyOrderPayments"].includes(event.key)) renderFriends();
    if (group && event.key === contactsKey()) renderGroup();
  });
})();
