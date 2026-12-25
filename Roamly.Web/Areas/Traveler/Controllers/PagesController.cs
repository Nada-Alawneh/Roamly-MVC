using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Mvc;
using Roamly.Web.Controllers;
using Roamly.Web.Data;
using Roamly.Web.Data.Entities;
using Roamly.Web.Services.Catalog;

namespace Roamly.Web.Areas.Traveler.Controllers;

[Area("Traveler")]
public sealed class PagesController : Controller
{
    [HttpGet("/about")]
    public IActionResult About() => View();

    [HttpGet("/booking-guide")]
    public IActionResult BookingGuide() => View();

    [HttpGet("/contact")]
    public IActionResult ContactUs() => View();

    [HttpPost("/contact")]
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
            return RedirectToAction(nameof(ContactUs), null, null, "write");
        }
        var recipient = settings["Support:Email"] ?? settings["Smtp:FromAddress"];
        if (!System.Net.Mail.MailAddress.TryCreate(recipient, out var support))
        {
            TempData["ContactError"] = "We couldn't send your message right now. Please try again or email us directly.";
            return RedirectToAction(nameof(ContactUs), null, null, "write");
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
        return RedirectToAction(nameof(ContactUs), null, null, "write");
    }


    public sealed record Moment(Guid Id, string Author, string Body, string? PlaceEnglish, string? PlaceArabic, string? Image, string? Video);
    public sealed record Home(List<Moment> Moments, List<Category> Interests, int Experiences, int Packages);

    [HttpGet("/")]
    public async Task<IActionResult> Index([FromServices] RoamlyDbContext db, [FromServices] SupplierCatalogService services, CancellationToken ct)
    {
        // Real community stories that carry their own photo or video: the most liked first, then the newest.
        // Three of them, each from a different place when there are enough.
        var posts = await db.CommunityPosts.AsNoTracking()
            .Where(row => !row.Author.IsSuspended && row.CommunityMedia.Any(media => media.StorageKey.StartsWith("/")))
            .OrderByDescending(row => row.Accounts.Count).ThenByDescending(row => row.CreatedUtc).Take(24)
            .Select(row => new
            {
                row.PostId, row.PlaceId, row.Body, row.Author.DisplayName, row.Author.RoleCode,
                PlaceEnglish = row.Place == null ? null : row.Place.EnglishName, PlaceArabic = row.Place == null ? null : row.Place.ArabicName,
                Media = row.CommunityMedia.OrderBy(media => media.MediaId).Select(media => new { media.MediaKind, media.StorageKey }).ToList()
            }).ToListAsync(ct);
        var varied = posts.DistinctBy(row => row.PlaceId).ToList();
        var moments = varied.Concat(posts.Except(varied)).Take(3).Select(row =>
        {
            var video = row.Media.FirstOrDefault(media => media.MediaKind == "Video" && media.StorageKey.StartsWith('/'))?.StorageKey;
            var image = row.Media.FirstOrDefault(media => media.MediaKind == "Image")?.StorageKey ?? (video is null ? null : CommunityController.ReelCover(video));
            return new Moment(row.PostId, CommunityController.AuthorName(row.PostId, row.DisplayName, row.RoleCode, row.Media.Select(media => media.StorageKey)),
                row.Body, row.PlaceEnglish, row.PlaceArabic, image, video);
        }).ToList();
        return View(new Home(moments, await db.Categories.AsNoTracking().OrderBy(row => row.CategoryId).ToListAsync(ct),
            (await services.PublicAsync(ct)).Count, await AgencyPackageAvailability.Published(db, DateTime.UtcNow).CountAsync(ct)));
    }

    [HttpGet("/jordan/narrative")]
    public IActionResult JordanNarrative() => View();

    [HttpGet("/pricing")]
    public IActionResult Pricing() => View();

    [HttpGet("/privacy")]
    public IActionResult PrivacyPolicy() => View();

    [HttpGet("/sign-in")]
    public IActionResult SignIn() => View();

    [HttpGet("/terms")]
    public IActionResult Terms() => View();

}
