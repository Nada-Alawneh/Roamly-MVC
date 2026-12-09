(() => {
  "use strict";
  const get = (id) => document.getElementById(id);
  const html = (value) => String(value ?? "").replace(/[&<>"']/g, (char) =>
    ({ "&": "&amp;", "<": "&lt;", ">": "&gt;", '"': "&quot;", "'": "&#39;" })[char]);
  const travelerInitials = (name = "Traveler") => name.trim().split(/\s+/).slice(0, 2).map((part) => part[0] || "").join("").toUpperCase();
  function chatTime(value) {
    const at = Date.parse(value);
    if (!Number.isFinite(at)) return "";
    return new Intl.DateTimeFormat(undefined, { month: "short", day: "numeric", hour: "numeric", minute: "2-digit" }).format(at);
  }

  function chatView({ view, platform, chat, readThreadKey, visibleChatRequests, threadMessages, outgoingMessage, incomingVersion, markThreadRead, replyLimit = 2000, conversationActions = () => "" }) {
    function renderChatList(requests) {
      const list = get("traveler-chat-list");
      const read = platform.read(readThreadKey, {});
      const query = chat.query.trim().toLocaleLowerCase();
      const matches = requests.map((request) => {
        const last = threadMessages(request).at(-1);
        const incoming = incomingVersion(request);
        return { request, last, at: last?.at || request.createdAt || "", unread: Boolean(incoming && read[request.id] !== incoming) };
      }).filter(({request}) => [request.travelerName, request.travelerEmail, request.serviceTitle].some((text) =>
        String(text || "").toLocaleLowerCase().includes(query)))
        .sort((a, b) => Number(b.unread) - Number(a.unread) || String(b.at).localeCompare(String(a.at)));

      list.innerHTML = matches.map(({request, last, unread}) => {
        const name = request.travelerName || "Traveler";
        const selected = request.id === chat.selected;
        return '<div class="chat-thread-row' + (selected ? ' chat-thread-selected' : '') + '">' +
          '<button class="thread' + (unread ? ' thread-unread' : '') + '" type="button" data-thread="' +
          html(request.id) + '" aria-pressed="' + selected + '"' + (unread ? ' aria-label="' + html(name) + ' · Unread conversation"' : '') +
          '><span class="thread-avatar" aria-hidden="true">' + html(travelerInitials(name)) + '</span><span class="thread-copy"><strong>' +
          html(name) + '</strong><small>' + html((outgoingMessage(last || {}) ? "You: " : "") + (last?.text || request.serviceTitle || "Booking conversation")) +
          '</small></span>' + (unread ? '<span class="thread-unread-dot" aria-hidden="true"></span>' : '') + '</button>' +
          '<button type="button" class="thread-delete secondary" data-delete-chat="' + html(request.id) +
          '" aria-label="Delete chat with ' + html(name) + '" title="Delete chat"><i class="fa-regular fa-trash-can" aria-hidden="true"></i></button></div>';
      }).join("") || '<p class="chat-list-empty">' + (query ? "No matching conversations." : "No traveler messages yet.") + '</p>';
    }

    function renderMessages() {
      const requests = visibleChatRequests();
      const selected = requests.find((request) => request.id === chat.selected);
      if (!selected) chat.selected = "";
      if (selected) markThreadRead(selected);
      const previousDraft = view.querySelector("[data-reply] textarea");
      const draft = previousDraft?.dataset.threadId === selected?.id ? previousDraft?.value || "" : "";
      view.innerHTML = '<div class="traveler-chat" data-chat-open="' + Boolean(selected) + '"><section class="traveler-chat-sidebar" aria-label="Conversations">' +
        '<h2>Chats</h2><label class="chat-search"><span class="sr-only">Search conversations</span><i class="fa-solid fa-magnifying-glass" aria-hidden="true"></i>' +
        '<input id="traveler-chat-search" type="search" placeholder="Search by name" value="' + html(chat.query) + '"></label>' +
        '<div class="chat-threads" id="traveler-chat-list"></div></section>' +
        (selected ? renderConversation(selected, draft) : '<section class="chat-no-selection"><i class="fa-regular fa-comments" aria-hidden="true"></i>' +
          '<h2>Select a conversation</h2><p>Traveler messages and your replies will appear here.</p></section>') + '</div>';
      renderChatList(requests);
      get("traveler-chat-search").addEventListener("input", (event) => {
        chat.query = event.target.value;
        renderChatList(visibleChatRequests());
      });
      const list = view.querySelector(".message-list");
      if (list) list.scrollTop = list.scrollHeight;
    }

    function renderConversation(request, draft) {
      const name = request.travelerName || "Traveler";
      return '<section class="conversation"><header class="conversation-head">' +
        '<button type="button" class="chat-back secondary" data-chat-back aria-label="Back to chats"><i class="fa-solid fa-chevron-left" aria-hidden="true"></i></button>' +
        '<span class="thread-avatar" aria-hidden="true">' + html(travelerInitials(name)) + '</span><div><h2>' + html(name) +
        '</h2><p>' + html(request.serviceTitle || "Booking conversation") + '</p></div>' + conversationActions(request) + '</header>' +
        '<div class="message-list" role="log" aria-label="Conversation messages">' +
        (threadMessages(request).map((message) => {
          const outgoing = outgoingMessage(message);
          return '<article class="message' + (outgoing ? ' outgoing' : '') + '"><span class="sr-only">' +
            html(outgoing ? "You" : message.from || name) + '</span><p>' + html(message.text) + '</p>' +
            '<small>' + html(chatTime(message.at)) + '</small></article>';
        }).join("") || '<p class="muted">Start the conversation with this traveler.</p>') + '</div>' +
        '<form class="composer" data-reply><label class="sr-only" for="traveler-chat-reply">Write a message</label>' +
        '<textarea id="traveler-chat-reply" name="reply" data-thread-id="' + html(request.id) +
        '" placeholder="Write a message…" rows="2" required maxlength="' + replyLimit + '">' + html(draft) + '</textarea>' +
        '<button type="submit">Send</button></form></section>';
    }
    return renderMessages;
  }

  function communityView({view, platform, account, seenCommunityKey, communityMentions, origin = "supplier-mentions"}) {
    function renderCommunity() {
      const seen = new Set(platform.read(seenCommunityKey, []));
      const posts = communityMentions();
      view.innerHTML = '<div class="community-notifications"><section class="community-panel"><div class="community-heading"><h2>Mentions &amp; reviews</h2><a class="button" href="../travelerDashboard/community.html?from=' + origin + '">Open Community <i class="fa-solid fa-arrow-up-right-from-square" aria-hidden="true"></i></a></div>' +
        '<div class="employee-filters community-filters">' +
        '<label class="employee-search">Search mentions and reviews<span class="employee-search-field">' +
        '<i class="fa-solid fa-magnifying-glass" aria-hidden="true"></i><input type="search" id="community-search" placeholder="Traveler, service, or keyword"></span></label>' +
        '<label>Post type<select id="community-type"><option value="">All posts</option><option value="mention">Mentions</option>' +
        '<option value="review">Reviews</option></select></label></div>' +
        '</section><p class="community-count" id="community-count" role="status"></p><section class="community-mention-list" aria-label="Community posts"></section></div>';

      const search = view.querySelector("#community-search");
      const type = view.querySelector("#community-type");
      const count = view.querySelector("#community-count");
      const list = view.querySelector(".community-mention-list");
      const normalize = (value) => String(value ?? "").normalize("NFKD").replace(/\p{M}/gu, "").toLowerCase();
      const entries = posts.map((post) => {
        const kind = post.supplierReview?.id === account.id ? "review" : "mention";
        const name = post.name || post.author || "Traveler";
        const body = String(post.text || post.caption || "").trim();
        const service = kind === "review" ? post.supplierReview.experience : "";
        return { post, kind, name, body, service, keywords: normalize([name, post.text, post.caption, post.textAr, post.place, post.placeAr, service].join(" ")) };
      });

      function updateResults() {
        const terms = normalize(search.value).trim().split(/\s+/).filter(Boolean);
        const matches = entries.filter(({ kind, keywords }) =>
          (!type.value || type.value === kind) && terms.every((term) => keywords.includes(term)));
        count.textContent = matches.length === 1 ? "1 post" : matches.length + " posts";
        list.innerHTML = matches.length ? matches.map(({ post, kind, name, body, service }) => {
          const review = kind === "review";
          const unread = !seen.has(post.id);
          const initials = name.trim().split(/\s+/).slice(0, 2).map((part) => part[0]).join("").toUpperCase();
          const rating = Number(post.rating);
          return '<article><a class="community-entry' + (unread ? ' is-unread' : '') + '" data-community-post="' +
            html(post.id) + '" href="../travelerDashboard/community.html?from=' + origin + '#post-' + encodeURIComponent(post.id) + '">' +
            '<span class="employee-initials" aria-hidden="true">' + html(initials) + '</span><div class="community-entry-body">' +
            '<h3>' + html(name) + '</h3><div class="community-entry-meta"><span class="community-kind"><i class="fa-solid fa-' +
            (review ? 'star' : 'at') + '" aria-hidden="true"></i> ' + (review ? 'Review' : 'Mention') + '</span>' +
            (review && rating >= 1 && rating <= 5 ? '<span aria-label="' + rating + ' out of 5 stars">' + rating + '/5</span>' : '') +
            (unread ? '<span class="community-new">New</span>' : '') +
            (service ? '<span>' + html(service) + '</span>' : '') + '</div>' +
            (body ? '<p>' + html(body.length > 180 ? body.slice(0, 180) + "…" : body) + '</p>' : '') +
            '</div><i class="fa-solid fa-chevron-right community-entry-arrow" aria-hidden="true"></i></a></article>';
        }).join("") : '<div class="community-empty">' + (posts.length
          ? '<p>No matching posts. Try a different search or post type.</p>'
          : '<h3>No mentions or reviews yet</h3><p>Traveler posts about your company or services will appear here.</p>') + '</div>';
      }

      search.addEventListener("input", updateResults);
      type.addEventListener("change", updateResults);
      updateResults();
    }
    return renderCommunity;
  }
  window.RoamlyPartnerViews = { chatView, communityView };
})();
