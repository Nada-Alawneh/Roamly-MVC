(() => {
  "use strict";
  const P = window.RoamlyPlatform;
  const partner = P.onboardingAccount();
  if (!partner) { location.replace("sign-in.html"); return; }
  if (P.partnerOnboardingPaid(partner)) { location.replace("set-password.html"); return; }

  const options = P.partnerOnboardingOptions(partner);
  const form = document.querySelector("form");
  const submit = form.querySelector("button");
  const feedback = form.querySelector("[role=status]");
  const planId = () => options.subscriptions[form.elements.period.value === "annual" ? 1 : 0];
  function render() {
    const format = (amount) => new Intl.NumberFormat(document.documentElement.lang, {style:"currency",currency:"USD"}).format(amount / 100);
    form.querySelector("[data-monthly-price]").textContent = format(P.plans[options.subscriptions[0]].amount);
    form.querySelector("[data-annual-price]").textContent = format(P.plans[options.subscriptions[1]].amount);
    const registration = P.partnerRegistered(partner.role, partner.email) ? 0 : P.plans[options.registration].amount;
    const subscription = P.plans[planId()].amount;
    form.querySelector("[data-registration-amount]").textContent = format(registration);
    form.querySelector("[data-subscription-amount]").textContent = format(subscription);
    form.querySelector("[data-total]").textContent = format(registration + subscription);
  }
  form.addEventListener("change", render);
  form.addEventListener("submit", async (event) => {
    event.preventDefault();
    submit.disabled = true;
    const selected = planId();
    try {
      const pay = () => P.completePartnerOnboardingPayment(selected);
      if (navigator.locks) await navigator.locks.request("roamly-partner-onboarding", pay);
      else pay();
      location.replace("set-password.html");
    } catch (error) {
      feedback.textContent = window.RoamlyI18n?.translate(error.message) || error.message;
      render();
      submit.disabled = false;
    }
  });
  document.addEventListener("roamly:languagechange", render);
  render();
})();
