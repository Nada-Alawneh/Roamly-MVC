(function () {
  "use strict";
  const fields = [
    ["host", "Host’s public name", "اسم المضيف للعرض", 100],
    ["dish", "Heritage dish", "الأكلة التراثية", 100],
    ["setting", "Hosting venue", "مكان الضيافة", 120],
    ["story", "What guests cook, learn and share", "شو رح يطبخوا ويتعلّموا ويتشاركوا", 600],
    ["meal", "Shared meal and dietary details", "الوجبة المشتركة والخيارات الغذائية", 250],
  ];
  const escape = (value) => String(value ?? "").replace(/[&<>"']/g, (ch) =>
    ({ "&": "&amp;", "<": "&lt;", ">": "&gt;", '"': "&quot;", "'": "&#39;" })[ch]);
  function editor(value = {}) {
    if (!value) value = {};
    return '<fieldset data-hosted-cooking><legend>Hosted cooking experience</legend>' +
      '<p class="muted">Agree on the host’s fee, venue and group size before publishing. Use names and media the host has agreed to share.</p>' +
      fields.map(([key, label, , limit]) => '<label>' + label + (key === "story"
        ? '<textarea name="cooking-' + key + '" maxlength="' + limit + '">' + escape(value[key]) + '</textarea>'
        : '<input name="cooking-' + key + '" maxlength="' + limit + '" value="' + escape(value[key]) + '">') + '</label>').join("") + '</fieldset>';
  }
  function read(data) {
    const info = Object.fromEntries(fields.map(([key, , , limit]) => [key, String(data.get("cooking-" + key) || "").trim().slice(0, limit)]));
    if (!Object.values(info).some(Boolean)) return null;
    if (Object.values(info).some((value) => !value)) throw new Error("Complete the host, dish, venue, activity and shared meal details.");
    return info;
  }
  function card(info, arabic = false) {
    if (!info) return "";
    return '<section class="hosted-cooking-card"><h3>' + (arabic ? "على سفرة أهل البلد" : "At the host’s table") +
      '</h3><p>' + escape(info.story) + '</p><dl>' + fields.filter(([key]) => key !== "story")
        .map(([key, label, ar]) => '<div><dt>' + (arabic ? ar : label) + '</dt><dd>' + escape(info[key]) + '</dd></div>').join("") + '</dl></section>';
  }
  window.RoamlyCooking = { editor, read, card };
})();
