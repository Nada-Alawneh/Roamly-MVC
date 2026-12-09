(() => {
  "use strict";
  const get = (id) => document.getElementById(id);
  const html = (value) => String(value ?? "").replace(/[&<>"']/g, (char) =>
    ({ "&": "&amp;", "<": "&lt;", ">": "&gt;", '"': "&quot;", "'": "&#39;" })[char]);
  const field = (name, label, value, attrs) => '<label>' + label + '<input name="' + name +
    '" value="' + html(value) + '" ' + attrs + '></label>';
  const categories = [
    { name: "Adventure & Nature", id: "adventure", types: [
      ["hiking", "Hiking trails"], ["sports", "Water & aerial sports"], ["transport", "Specialized transport"]
    ] },
    { name: "Culinary & Food", id: "culinary", types: [
      ["cooking", "Cooking Classes & Tastings"], ["farms", "Tourism Farms"]
    ] },
    { name: "Culture & History", id: "culture", types: [
      ["guides", "Licensed tour guides"], ["crafts", "Crafts & heritage workshops"]
    ] }
  ];
  const letters = "abcdefghijklmnopqrstuvwxyz";
  const languageNames = new Intl.DisplayNames(["en"], { type: "language", fallback: "none" });
  const availableLanguages = [...new Set([...letters].flatMap((first) => [...letters].map((second) =>
    languageNames.of(first + second))).filter(Boolean).concat(["Filipino", "Mandarin Chinese", "Cantonese"]))].sort();

  function renderLanguagePicker(currentLanguages) {
    const picker = get("employee-language-picker");
    const search = get("employee-language-search");
    const options = get("employee-language-options");
    const assigned = get("employee-language-selection");
    const selected = new Set(currentLanguages);
    const available = [...new Set([...availableLanguages, ...currentLanguages])].sort((a, b) => a.localeCompare(b));

    function showOptions(open) {
      options.hidden = !open;
      search.setAttribute("aria-expanded", String(open));
    }
    function refresh() {
      const query = search.value.trim().toLocaleLowerCase();
      const matches = available.filter((name) => !selected.has(name) && name.toLocaleLowerCase().includes(query));
      options.innerHTML = matches.map((name) =>
        '<li><button type="button" data-language-add="' + html(name) + '">' + html(name) + '</button></li>').join("") ||
        '<li class="muted">No matching languages.</li>';
      assigned.innerHTML = [...selected].map((name) =>
        '<span class="language-chip">' + html(name) + '<input type="hidden" name="languages" value="' + html(name) +
        '"><button type="button" data-language-remove="' + html(name) + '" aria-label="Remove ' + html(name) + '">×</button></span>').join("");
    }
    search.addEventListener("focus", () => showOptions(true));
    search.addEventListener("click", () => showOptions(true));
    search.addEventListener("input", () => { refresh(); showOptions(true); });
    search.addEventListener("keydown", (event) => {
      if (event.key === "Enter") event.preventDefault();
      if (event.key === "ArrowDown") {
        event.preventDefault();
        showOptions(true);
        options.querySelector("button")?.focus();
      }
    });
    picker.addEventListener("keydown", (event) => {
      if (event.key !== "Escape" || options.hidden) return;
      event.preventDefault();
      search.focus();
      showOptions(false);
    });
    picker.addEventListener("focusout", (event) => {
      if (event.relatedTarget && !picker.contains(event.relatedTarget)) showOptions(false);
    });
    picker.addEventListener("click", (event) => {
      const add = event.target.closest("[data-language-add]");
      const remove = event.target.closest("[data-language-remove]");
      if (add) {
        selected.add(add.dataset.languageAdd);
        search.value = "";
        refresh();
        search.focus();
        showOptions(false);
      } else if (remove) {
        selected.delete(remove.dataset.languageRemove);
        refresh();
        search.focus();
      }
    });
    refresh();
  }

  const isQualificationImage = (value) => /^data:image\/(?:png|jpeg|webp);base64,[a-z0-9+/=]+$/i.test(value || "");

  function employeeDetails(employee) {
    const existingImage = isQualificationImage(employee.qualificationImage);
    return field("name", "Full name", employee.name, "required maxlength=100") +
      '<div class="employee-detail-grid">' + field("phone", "Work phone (optional)", employee.phone, "type=tel maxlength=40") +
      field("email", "Work email (optional)", employee.email, "type=email maxlength=160") + '</div>' +
      '<div id="employee-language-picker"><label for="employee-language-search">Languages used with travelers</label>' +
      '<input id="employee-language-search" type="search" placeholder="Choose a language" autocomplete="off" aria-controls="employee-language-options" aria-expanded="false">' +
      '<ul id="employee-language-options" aria-label="Available languages" tabindex="0" hidden></ul>' +
      '<div class="language-selection" id="employee-language-selection"></div></div>' +
      '<label>Qualification or license image (optional)<input type="file" name="qualificationImage" accept="image/jpeg,image/png,image/webp"></label>' +
      (existingImage ? '<div class="employee-qualification-preview"><img src="' + html(employee.qualificationImage) +
        '" alt="Saved qualification or license"><label class="choice"><input type="checkbox" name="removeQualificationImage"> Remove image</label></div>' : '');
  }

  function branchChoices(employee) {
    const active = employee.serviceBranches || employee.serviceCategories || [];
    return categories.map(({name, types}) => '<fieldset><legend>' + html(name) + '</legend>' +
      types.map(([id, label]) => '<label class="choice"><input type="checkbox" name="serviceBranch" value="' + id + '"' +
        (active.includes(id) ? " checked" : "") + '>' + html(label) + '</label>').join("") + '</fieldset>').join("");
  }

  function readQualificationImage(file) {
    return new Promise((resolve, reject) => {
      const reader = new FileReader();
      reader.onload = () => isQualificationImage(reader.result) ? resolve(reader.result) : reject(new Error("Choose a JPG, PNG, or WebP image."));
      reader.onerror = () => reject(new Error("Could not read the image. Please try again."));
      reader.readAsDataURL(file);
    });
  }

  function showEmployeePane(name) {
    const details = get("employee-details-pane");
    const assignments = get("employee-assignment-pane");
    if (!details || !assignments) return;
    for (const tab of get("editor-form").querySelectorAll("[data-employee-pane]")) {
      tab.setAttribute("aria-pressed", String(tab.dataset.employeePane === name));
    }
    details.hidden = name !== "details";
    assignments.hidden = name !== "assignments";
    get("fields").scrollTop = 0;
  }

  function employeeForm(employee) {
    return '<div class="employee-editor-tabs" aria-label="Employee editor"><button type="button" data-employee-pane="details" aria-pressed="true">Details</button><button type="button" data-employee-pane="assignments" aria-pressed="false">Service assignments</button></div>' +
      '<section id="employee-details-pane" class="employee-editor-pane">' + employeeDetails(employee) + '</section>' +
      '<section id="employee-assignment-pane" class="employee-editor-pane" hidden>' + branchChoices(employee) + '</section>';
  }
  function directoryToolbar(addButton, query, placeholder) {
    return '<section class="card employee-toolbar"><div class="employee-toolbar-head"><div><h2>Company directory</h2>' +
      '<p id="employee-total"></p></div>' +
      addButton + '</div>' +
      '<div class="employee-filters employee-directory-filters"><label class="employee-search"><span>Search employees or services</span>' +
      '<span class="employee-search-field"><i class="fa-solid fa-magnifying-glass" aria-hidden="true"></i><input type="search" id="employee-search" placeholder="' + html(placeholder) + '" value="' +
      html(query) + '"></span></label><label>Filter by category<select id="employee-filter"><option value="all">Choose a category</option>' +
      categories.map(({id, name}) => '<option value="' + id + '">' + html(name) + '</option>').join("") +
      '</select></label><label>Service branch<select id="employee-branch"></select></label></div></section><div id="employee-groups"></div>';
  }
  window.RoamlyTeamEditor = { directoryToolbar, categories, employeeForm, renderLanguagePicker, showEmployeePane, isQualificationImage, readQualificationImage };
})();
