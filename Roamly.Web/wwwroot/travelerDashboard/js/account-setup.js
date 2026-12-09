(() => {
  "use strict";
  const P = window.RoamlyPlatform;
  const setupKey = "roamlyPasswordSetupEmail";
  const email = sessionStorage.getItem(setupKey);
  const partner = P.onboardingAccount();
  if (!email || !partner) { location.replace("sign-in.html"); return; }
  if (!P.partnerOnboardingPaid(partner)) { location.replace("partner-onboarding.html"); return; }
  const form = document.querySelector("form");
  const feedback = form.querySelector("[role=status]");
  const submit = form.querySelector("button");
  async function hash(text) {
    const digest = await crypto.subtle.digest("SHA-256", new TextEncoder().encode(text));
    return Array.from(new Uint8Array(digest), (byte) => byte.toString(16).padStart(2, "0")).join("");
  }
  form.addEventListener("submit", async (event) => {
    event.preventDefault();
    submit.disabled = true;
    const {temporary, password, confirm} = form.elements;
    try {
      if (password.value !== confirm.value) throw new Error("The new passwords do not match.");
      if (password.value === temporary.value) throw new Error("Choose a different password.");
      const [oldHash, newHash] = await Promise.all([hash(temporary.value), hash(password.value)]);
      const accounts = P.read("roamlyLocalAccounts", []);
      const account = accounts.find((entry) => entry.email === email && entry.mustChangePassword && !entry.suspended);
      if (!account || (account.agencyStatus || account.supplierStatus) !== "approved" || account.passwordHash !== oldHash) {
        throw new Error("Check your temporary password and application status.");
      }
      if (!P.partnerOnboardingPaid(account)) throw new Error("Complete your registration and subscription first.");
      account.passwordHash = newHash;
      delete account.mustChangePassword;
      P.write("roamlyLocalAccounts", accounts);
      sessionStorage.removeItem(setupKey);
      localStorage.removeItem("roamlySignedInEmail");
      sessionStorage.setItem("roamlySignedInEmail", email);
      location.replace(account.role === "agency" ? "../agencyDashboard/index.html" : "../supplierDashboard/index.html");
    } catch (error) {
      feedback.textContent = error.message;
      submit.disabled = false;
    }
  });
})();
