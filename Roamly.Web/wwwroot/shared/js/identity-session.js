document.addEventListener("click", async function (event) {
  const control = event.target.closest("#logoutBtn, [data-logout], .logout-link, .profile-dropdown__logout");
  const token = document.querySelector("#roamly-session-token input");
  if (!control || !token) return;
  event.preventDefault();
  event.stopImmediatePropagation();
  try {
    const response = await fetch("/account/session/logout", {
      method: "POST", headers: { RequestVerificationToken: token.value }
    });
    if (!response.ok) throw new Error("Sign-out could not be completed.");
    for (const storage of [localStorage, sessionStorage]) storage.removeItem("roamlySignedInEmail");
    location.replace("/travelerDashboard/sign-in.html");
  } catch {
    window.alert("Sign-out could not be completed. Please try again.");
  }
}, true);
