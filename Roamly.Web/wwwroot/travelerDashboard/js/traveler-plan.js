const planForm = document.querySelector("[data-traveler-plan]");
if (planForm) {
    const origin = planForm.querySelector("[data-plan-origin]");
    const local = planForm.querySelector("[data-plan-local]");
    const inbound = planForm.querySelector("[data-plan-inbound]");
    const results = [...document.querySelectorAll("[data-plan-result]")];
    const note = planForm.querySelector("[data-plan-language-note]");
    const basicNote = planForm.querySelector("[data-basic-plan-note]");
    const generate = planForm.querySelector("[data-ai-submit]");
    const progress = planForm.querySelector("[data-ai-progress]");
    let detailsChanged = false;
    let generating = false;

    function updateResults() {
        const mismatch = Boolean(planForm.dataset.resultLanguage) &&
            planForm.dataset.resultLanguage !== document.documentElement.lang;
        note.hidden = !mismatch || detailsChanged || generating;
        if (basicNote) basicNote.hidden = mismatch || detailsChanged || generating;
        for (const section of results) {
            section.hidden = mismatch || detailsChanged;
            section.querySelectorAll("textarea, button").forEach(control => control.disabled = section.hidden);
        }
    }

    function updateArrival() {
        const fromAbroad = origin.value === "Inbound";
        for (const [group, visible] of [[local, !fromAbroad], [inbound, fromAbroad]]) {
            const field = group.querySelector("input,select");
            group.hidden = !visible;
            field.disabled = !visible;
            field.required = visible;
        }
    }
    origin.addEventListener("change", updateArrival);
    document.addEventListener("roamly:languagechange", updateResults);
    updateResults();
    planForm.addEventListener("input", event => {
        if (!event.target.matches("input, select")) return;
        detailsChanged = true;
        updateResults();
    });
    planForm.addEventListener("submit", event => {
        if (generating) {
            event.preventDefault();
            return;
        }
        if (event.submitter !== generate) return;
        generating = true;
        generate.setAttribute("aria-disabled", "true");
        progress.hidden = false;
        updateResults();
    });
    window.addEventListener("pageshow", () => {
        generating = false;
        generate.removeAttribute("aria-disabled");
        progress.hidden = true;
        updateArrival();
        updateResults();
    });
    updateArrival();
}
