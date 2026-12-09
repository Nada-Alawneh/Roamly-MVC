using Microsoft.AspNetCore.Mvc;

namespace Roamly.Web.Areas.Traveler.Controllers;

[Area("Traveler")]
[Route("travelerDashboard")]
public sealed class PagesController : Controller
{
    [HttpGet("about.html")]
    public IActionResult About() => View();

    [HttpGet("adventure-marketplace.html")]
    public IActionResult AdventureMarketplace() => View();

    [HttpGet("ai-planner.html")]
    public IActionResult AiPlanner() => View();

    [HttpGet("booking-guide.html")]
    public IActionResult BookingGuide() => View();

    [HttpGet("community.html")]
    public IActionResult Community() => View();

    [HttpGet("Contact-Us.html")]
    public IActionResult ContactUs() => View();

    [HttpGet("deals.html")]
    public IActionResult Deals() => View();

    [HttpGet("destinations.html")]
    public IActionResult Destinations() => View();

    [HttpGet("index.html")]
    public IActionResult Index() => View();

    [HttpGet("itineraries.html")]
    public IActionResult Itineraries() => View();

    [HttpGet("jordan-narrative.html")]
    public IActionResult JordanNarrative() => View();

    [HttpGet("partner-onboarding.html")]
    public IActionResult PartnerOnboarding() => View();

    [HttpGet("payment.html")]
    public IActionResult Payment() => View();

    [HttpGet("pricing.html")]
    public IActionResult Pricing() => View();

    [HttpGet("privacy-policy.html")]
    public IActionResult PrivacyPolicy() => View();

    [HttpGet("profile.html")]
    public IActionResult Profile() => View();

    [HttpGet("set-password.html")]
    public IActionResult SetPassword() => View();

    [HttpGet("settings.html")]
    public IActionResult Settings() => View();

    [HttpGet("sign-in.html")]
    public IActionResult SignIn() => View();

    [HttpGet("terms.html")]
    public IActionResult Terms() => View();

    [HttpGet("trip.html")]
    public IActionResult Trip() => View();
}
