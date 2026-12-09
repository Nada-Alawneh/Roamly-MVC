(function () {
  "use strict";
  const tr = (en, ar) => document.documentElement.lang === "ar" ? ar : en;
  function element(tag, text) {
    const node = document.createElement(tag);
    if (text) node.textContent = text;
    return node;
  }
  function render(plan, id) {
    const root = element("section");
    root.className = "shared-plan-review";
    const platform = window.RoamlyPlatform;
    const key = "roamlySharedPlanCopy:" + platform.email() + ":" + id;
    function show(editing) {
      const copy = platform.read(key, null);
      const current = copy || plan;
      root.replaceChildren(element("h3", copy ? tr("Your edited copy", "نسختك المعدّلة") : tr("Trip plan", "خطة الرحلة")));
      const fields = [
        [tr("Route", "المسار"), current.route],
        [tr("Date", "التاريخ"), current.date],
        [tr("Arrangements", "الترتيبات"), (current.arrangements || []).join("\n")],
        ...(current.days || []).map((day) => [day.title, day.activities.join("\n")]),
      ];
      const addDay = element("button", tr("Add day", "أضيفي يوم"));
      addDay.type = "button";
      addDay.className = "btn btn--soft";
      const form = element("form");
      form.className = "shared-plan-editor";
      if (editing) {
        const inputs = [];
        const addField = ([title, value], index) => {
          const group = element("div");
          const label = element("label", index < 3 ? title : tr("Day details", "تفاصيل اليوم"));
          const heading = index < 3 ? null : element("input");
          if (heading) {
            heading.className = "input";
            heading.value = title;
            heading.setAttribute("aria-label", tr("Day title", "عنوان اليوم"));
            group.append(heading);
            const remove = element("button", tr("Remove day", "احذفي اليوم"));
            remove.className = "btn btn--soft";
            remove.type = "button";
            remove.onclick = () => group.remove();
            group.append(remove);
          }
          const input = element(index < 2 ? "input" : "textarea");
          input.className = "input";
          input.value = value || "";
          input.maxLength = 3000;
          label.append(input);
          group.append(label);
          form.insertBefore(group, addDay);
          inputs.push({ group, heading, input });
        };
        form.append(addDay);
        fields.forEach(addField);
        addDay.onclick = () => addField([tr("New day", "يوم جديد"), ""], inputs.length);
        const save = element("button", tr("Save my copy", "احفظي نسختي"));
        save.className = "btn btn--primary";
        const cancel = element("button", tr("Cancel", "إلغاء"));
        cancel.className = "btn btn--soft";
        cancel.type = "button";
        cancel.onclick = () => show(false);
        form.append(save, cancel);
        form.onsubmit = (event) => {
          event.preventDefault();
          if (!platform.account()) return;
          const lines = (input) => input.value.split("\n").map((line) => line.trim()).filter(Boolean);
          platform.write(key, {
            route: inputs[0].input.value.trim(), date: inputs[1].input.value.trim(), arrangements: lines(inputs[2].input),
            days: inputs.slice(3).filter(({ group }) => form.contains(group)).map(({ heading, input }) => ({
              title: heading.value.trim(), activities: lines(input),
            })),
          });
          show(false);
        };
        root.append(form);
        return;
      }
      root.append(element("p", [current.route, current.date].filter(Boolean).join(" · ")));
      fields.slice(2).forEach(([title, value]) => {
        if (!value) return;
        const list = element("ul");
        value.split("\n").forEach((line) => list.append(element("li", line)));
        root.append(element("h4", title), list);
      });
      const edit = element("button", tr("Edit my copy", "عدّلي نسختي"));
      edit.type = "button";
      edit.className = "btn btn--soft";
      edit.onclick = () => show(true);
      root.append(edit);
      if (copy) {
        const original = element("details");
        original.append(element("summary", tr("See original plan", "اعرضي الخطة الأصلية")));
        for (const line of [plan.route, plan.date, ...(plan.arrangements || []), ...(plan.days || []).flatMap(({ title, activities }) => [title, ...activities])]) {
          original.append(element("p", line));
        }
        root.append(original);
      }
    }
    show(false);
    return root;
  }
  window.RoamlySharedPlan = { render };
})();
