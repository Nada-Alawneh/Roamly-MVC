// Asks before an action that cannot simply be repeated: publish, sign, accept, decline, cancel or delete.
// The question sits on the button, or on its form: data-confirm-title, data-confirm, data-confirm-yes and data-confirm-danger.
(() => {
    const make = (tag, className, parent) => {
        const element = document.createElement(tag);
        if (className) element.className = className;
        parent?.append(element);
        return element;
    };
    let dialog, title, text, yes, no, waiting;
    function build() {
        dialog = make("dialog", "ask-dialog", document.body);
        title = make("h2", "", dialog);
        text = make("p", "", dialog);
        title.id = "ask-title";
        text.id = "ask-text";
        dialog.setAttribute("aria-labelledby", title.id);
        dialog.setAttribute("aria-describedby", text.id);
        const row = make("div", "", dialog);
        yes = make("button", "", row);
        no = make("button", "btn btn--soft", row);
        yes.type = no.type = "button";
        no.textContent = "Go back";
        no.addEventListener("click", () => dialog.close());
        dialog.addEventListener("click", event => { if (event.target === dialog) dialog.close(); });
        dialog.addEventListener("close", () => { waiting = null; });
        yes.addEventListener("click", () => {
            const { form, button } = waiting;
            dialog.close();
            form.dataset.confirmed = "true";
            if (button) form.requestSubmit(button);
            else form.requestSubmit();
            delete form.dataset.confirmed;
        });
    }
    // Before any other listener of the form, which then runs only after the answer.
    window.addEventListener("submit", event => {
        const form = event.target, button = event.submitter;
        const source = button?.dataset.confirmTitle ? button : form.dataset.confirmTitle ? form : null;
        if (!source || form.dataset.confirmed || !window.HTMLDialogElement) return;
        event.preventDefault();
        event.stopImmediatePropagation();
        if (!dialog) build();
        const ask = source.dataset;
        const danger = "confirmDanger" in ask;
        title.textContent = ask.confirmTitle;
        text.textContent = ask.confirm || "";
        text.hidden = !ask.confirm;
        yes.textContent = ask.confirmYes || "Yes, continue";
        yes.className = `btn ${danger ? "btn--danger" : "btn--primary"}`;
        waiting = { form, button };
        dialog.showModal();
        no.focus();
    }, true);
})();
