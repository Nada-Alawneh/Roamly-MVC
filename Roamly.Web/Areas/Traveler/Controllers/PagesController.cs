using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Mvc;

namespace Roamly.Web.Areas.Traveler.Controllers;

[Area("Traveler")]
[Route("travelerDashboard")]
public sealed class PagesController : Controller
{
    [HttpGet("about.html")]
    public IActionResult About() => View();

    [HttpGet("adventure-marketplace.html")]
    public IActionResult AdventureMarketplace(string? view) =>
        LocalRedirect(view == "chats" && User.IsInRole("Traveler") ? "/inbox" : "/jordan/offers?kind=services");

    [HttpGet("ai-planner.html")]
    public IActionResult AiPlanner() => LocalRedirect("/jordan/plan");

    [HttpGet("booking-guide.html")]
    public IActionResult BookingGuide() => View();

    [HttpGet("Contact-Us.html")]
    public IActionResult ContactUs() => View();

    [HttpPost("Contact-Us.html")]
    [Microsoft.AspNetCore.Mvc.ValidateAntiForgeryToken]
    [Microsoft.AspNetCore.RateLimiting.EnableRateLimiting("contact")]
    public async Task<IActionResult> SendContact(string? email, string? message, bool urgent,
        [FromServices] Roamly.Web.Services.Email.SmtpIdentityEmailSender sender,
        [FromServices] IConfiguration settings, CancellationToken ct)
    {
        email = email?.Trim();
        message = message?.Trim();
        if (email is not { Length: > 0 and <= 254 } ||
            !System.Net.Mail.MailAddress.TryCreate(email, out var address) || address.Address != email ||
            message is not { Length: >= 10 and <= 3000 })
        {
            TempData["ContactError"] = "Enter a valid email and a message between 10 and 3000 characters.";
            return RedirectToAction(nameof(ContactUs));
        }
        var recipient = settings["Support:Email"] ?? settings["Smtp:FromAddress"];
        if (!System.Net.Mail.MailAddress.TryCreate(recipient, out var support))
        {
            TempData["ContactError"] = "We couldn't send your message right now. Please try again or email us directly.";
            return RedirectToAction(nameof(ContactUs));
        }
        try
        {
            await sender.SendAsync(support.Address, urgent ? "Urgent request · Roamly" : "New message · Roamly",
                $"Reply to {address.Address}\n\n{message}", ct);
            TempData["ContactSuccess"] = "Your message reached the Roamly team.";
        }
        catch (Exception error) when (error is System.Net.Mail.SmtpException or InvalidOperationException)
        {
            TempData["ContactError"] = "We couldn't send your message right now. Please try again or email us directly.";
        }
        return RedirectToAction(nameof(ContactUs));
    }


    [HttpGet("deals.html")]
    public IActionResult Deals() => LocalRedirect("/jordan/journey");

    [HttpGet("destinations.html")]
    public IActionResult Destinations() => LocalRedirect("/travelerDashboard/jordan-narrative.html" + Request.QueryString);

    [HttpGet("index.html")]
    public IActionResult Index() => View();

    [HttpGet("itineraries.html")]
    public IActionResult Itineraries() => LocalRedirect("/jordan/my-trips");

    [HttpGet("jordan-narrative.html")]
    public IActionResult JordanNarrative() => View();

    [HttpGet("partner-onboarding.html")]
    public IActionResult PartnerOnboarding() => View();

    [HttpGet("payment.html")]
    public IActionResult Payment(string? plan) => plan switch
    {
        "solo" => LocalRedirect("/traveler-plans/traveler-trip"),
        "pro" => LocalRedirect("/traveler-plans/traveler-monthly"),
        "family" => LocalRedirect("/traveler-plans/traveler-annual"),
        "supplier-starter" or "supplier" or "supplier-annual" => LocalRedirect(User.IsInRole("Supplier") ? "/subscriptions" : "/travelerDashboard/sign-in.html?register=supplier"),
        "agency-registration" or "agency-monthly" or "agency-annual" => LocalRedirect(User.IsInRole("Agency") ? "/subscriptions" : "/travelerDashboard/sign-in.html?register=agency"),
        _ => LocalRedirect("/travelerDashboard/pricing.html")
    };

    [HttpGet("pricing.html")]
    public IActionResult Pricing() => View();

    [HttpGet("privacy-policy.html")]
    public IActionResult PrivacyPolicy() => View();

    [HttpGet("profile.html")]
    public IActionResult Profile() => LocalRedirect("/account/preferences#profile");

    [HttpGet("set-password.html")]
    public IActionResult SetPassword() => View();

    [HttpGet("settings.html")]
    public IActionResult Settings() => LocalRedirect("/account/preferences#preferences");

    [HttpGet("sign-in.html")]
    public IActionResult SignIn() => View();

    [HttpGet("terms.html")]
    public IActionResult Terms() => View();

    [HttpGet("trip.html")]
    public IActionResult Trip() => LocalRedirect("/jordan/my-trips");
}
