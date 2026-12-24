using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using Roamly.Web.Data;
using Roamly.Web.Data.Entities;
using Roamly.Web.Services.AI;

namespace Roamly.Web.Controllers;

[Authorize(Roles = "Traveler,Supplier,Agency,Host,Admin")]
[AutoValidateAntiforgeryToken]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
[Route("assistant")]
public sealed class AssistantController(RoamlyDbContext db, UserManager<RoamlyIdentityUser> users,
    RoleAiContext context, AssistantAnswers answers, IAntiforgery csrf, RoleAnswers direct) : Controller
{
    public sealed record Page(string Role, IReadOnlyList<RoleAiContext.Record> Records, Guid? Selected, string? Question,
        string? Answer, Guid Account);

    [HttpGet("")]
    public async Task<IActionResult> Index(Guid? recordId, CancellationToken ct)
    {
        var actor = await Actor(ct);
        if (actor is null) return Forbid();
        var records = await context.Records(actor.RoleCode, actor.AccountId, ct);
        if (recordId != null && records.All(row => row.Id != recordId)) return NotFound();
        return View(new Page(actor.RoleCode, records, recordId, null, null, actor.AccountId));
    }

    [HttpPost("")]
    [EnableRateLimiting("roamly-ai")]
    public async Task<IActionResult> Ask(Guid? recordId, string? question, string? language, CancellationToken ct, string? previousQuestion = null)
    {
        var actor = await Actor(ct);
        if (actor is null) return Forbid();
        var records = await context.Records(actor.RoleCode, actor.AccountId, ct);
        if (recordId != null && records.All(row => row.Id != recordId)) return NotFound();
        var wantsJson = Request.GetTypedHeaders().Accept?.Any(value => value.MediaType == "application/json") == true;
        IActionResult Page(string? asked, string? answered) =>
            View("Index", new Page(actor.RoleCode, records, recordId, asked, answered, actor.AccountId));
        if (question?.Trim() is not { Length: > 0 and <= 700 } text)
        {
            const string error = "Enter a question of up to 700 characters.";
            if (wantsJson) return BadRequest(new { error });
            TempData["HostingError"] = error;
            return Page(null, null);
        }
        var arabic = language == "ar";
        var earlier = previousQuestion?.Trim() is { Length: > 0 and <= 700 } valid ? valid : null;

        if (actor.RoleCode == "Agency" && RoleAnswers.IsHotelQuestion(text))
        {
            var area = JordanGuideController.Stops.FirstOrDefault(stop => text.Contains(stop.Name, StringComparison.OrdinalIgnoreCase) ||
                text.Contains(stop.ArabicName, StringComparison.Ordinal))?.Name
                ?? (recordId is null ? null : await db.AgencyPackages.Where(row => row.PackageId == recordId && row.AgencyId == actor.AccountId)
                    .Select(row => row.Place.EnglishName).SingleOrDefaultAsync(ct));
            var places = await db.Places.AsNoTracking().Where(row => row.IsActive)
                .Select(row => new { row.EnglishName, row.ArabicName }).ToListAsync(ct);
            area ??= places.OrderByDescending(row => row.EnglishName.Length).FirstOrDefault(row =>
                text.Contains(row.EnglishName, StringComparison.OrdinalIgnoreCase) || text.Contains(row.ArabicName, StringComparison.Ordinal))?.EnglishName;
            var reply = area is null
                ? (arabic ? "اكتب اسم المكان، مثل: فنادق قريبة من البتراء." : "Name the place, for example: hotels near Petra.")
                : (arabic ? "هاي الفنادق القريبة على الخريطة. الأسعار بتفتح من Google للعرض بس، وتأكيد الغرف مع الفندق." :
                    "These are the nearby hotels on the map. Google shows their prices for reference; confirm rooms with the hotel.");
            return wantsJson ? Json(new { answer = reply, hotelArea = area }) : Page(text, reply);
        }

        string? fixedReply = actor.RoleCode != "Admin" && RoleAnswers.AsksForOthers(text)
            ? (arabic ? "بقدر أعرض بس سجلات حسابك. بيانات الحسابات الثانية مش متاحة إلك."
                : "I can only show your own account's records. Other accounts' data is not available to you.")
            : actor.RoleCode == "Traveler" ? RoleAnswers.Place(text, arabic) : null;
        if (fixedReply is not null) return wantsJson ? Json(new { answer = fixedReply }) : Page(text, fixedReply);
        if (await direct.Find(actor.RoleCode, actor.AccountId, text, recordId != null, arabic, ct) is { } exact)
            return wantsJson ? Json(new { answer = exact, source = "records" }) : Page(text, exact);

        var facts = await context.For(actor.RoleCode, actor.AccountId, recordId, text, ct, earlier, language);
        if (facts is null)
        {
            var overview = await direct.Find(actor.RoleCode, actor.AccountId, "summary", false, arabic, ct);
            facts = new RoleAiContext.Context("Answer from this account overview. If the question needs one particular record, ask the user to choose it.",
                new { AccountOverview = overview, Guide = RoamlyHelp.Workspace(actor.RoleCode, arabic) });
        }

        AssistantAnswers.Answer? answer = null;
        using (var answerTime = CancellationTokenSource.CreateLinkedTokenSource(ct))
        {
            answerTime.CancelAfter(TimeSpan.FromSeconds(55));
            try { answer = await answers.Draft(facts, text, language, answerTime.Token); }
            catch (OperationCanceledException) when (!ct.IsCancellationRequested && answerTime.IsCancellationRequested) { }
        }
        if (answer is null && facts.RecordSummary is { } summary)
            answer = new AssistantAnswers.Answer(arabic
                ? $"ملخّص السجل عند تعذّر ردّ المساعد: {summary}"
                : $"Record summary while the assistant is unavailable: {summary}");
        var result = answer?.Text?.Trim() is { Length: > 0 and <= 3200 } value ? value : null;
        if (result is null)
        {
            const string unavailable = "The AI assistant is unavailable. You can continue manually.";
            if (wantsJson) return StatusCode(StatusCodes.Status503ServiceUnavailable, new { error = unavailable });
            TempData["HostingError"] = unavailable;
        }
        return wantsJson ? Json(new { answer = result }) : Page(text, result);
    }

    [HttpGet("concierge-token")]
    [AllowAnonymous]
    public IActionResult ConciergeToken() => Json(new { token = csrf.GetAndStoreTokens(HttpContext).RequestToken });

    [HttpPost("concierge")]
    [AllowAnonymous]
    [EnableRateLimiting("roamly-ai")]
    public async Task<IActionResult> Concierge(string? question, string? language, string? previousQuestion, CancellationToken ct)
    {
        var actor = User.Identity?.IsAuthenticated == true ? await Actor(ct) : null;
        if (question?.Trim() is not { Length: > 0 and <= 700 } text) return BadRequest();
        var earlier = previousQuestion?.Trim() is { Length: > 0 and <= 700 } valid ? valid : null;
        var arabicLetters = text.Count(ch => char.IsLetter(ch) &&
            ch is (>= '\u0600' and <= '\u06ff') or (>= '\u0750' and <= '\u077f') or (>= '\u0870' and <= '\u08ff'));
        var englishLetters = text.Count(char.IsAsciiLetter);
        var arabic = arabicLetters == englishLetters ? language == "ar" : arabicLetters > englishLetters;
        language = arabic ? "ar" : "en";
        if (RoamlyHelp.Find(actor?.RoleCode, text, arabic) is { } help)
            return Json(new { answer = help, source = "guide" });
        if ((actor is null || actor.RoleCode == "Traveler") && RoleAnswers.Place(text, arabic) is { } place)
            return Json(new { answer = place, source = "guide" });
        // Signed-in users get their own records; visitors get the published catalog only.
        if (await direct.Find(actor?.RoleCode ?? "Traveler", actor?.AccountId ?? Guid.Empty, text, false, arabic, ct) is { } exact)
        {
            var catalogQuestion = text.Contains("package", StringComparison.OrdinalIgnoreCase) ||
                text.Contains("services", StringComparison.OrdinalIgnoreCase) || text.Contains("باق") || text.Contains("خدمات");
            var namesPlace = JordanGuideController.Stops.Any(stop => text.Contains(stop.Name, StringComparison.OrdinalIgnoreCase) ||
                text.Contains(stop.ArabicName, StringComparison.Ordinal));
            if (actor is null && !catalogQuestion)
                return Json(new { answer = arabic ? "سجّل الدخول عشان أعرض حجوزاتك وفواتيرك ورحلاتك."
                    : "Sign in to see your bookings, invoices and saved trips.", source = "guide" });
            if (!namesPlace)
                return Json(new { answer = exact, source = "records" });
        }
        using var budget = CancellationTokenSource.CreateLinkedTokenSource(ct);
        budget.CancelAfter(TimeSpan.FromSeconds(55));
        string? result = null;
        try
        {
            var lookupText = text + " " + earlier;
            var asksAboutCatalog = new[] { "عرض", "عروض", "باق", "بكج", "تجرب", "offer", "package", "experience" }
                .Any(word => lookupText.Contains(word, StringComparison.OrdinalIgnoreCase));
            var publicOffers = asksAboutCatalog && (actor is null || actor.RoleCode == "Traveler")
                ? await context.PublicOffers(text, earlier, arabic, budget.Token) : null;
            var facts = actor?.RoleCode == "Traveler" && !asksAboutCatalog
                ? await context.For(actor.RoleCode, actor.AccountId, null, text, budget.Token, earlier, language)
                : null;
            var records = actor is not null && actor.RoleCode != "Traveler"
                ? (await context.Records(actor.RoleCode, actor.AccountId, budget.Token)).Take(8).ToArray() : [];
            if (actor is not null && records.FirstOrDefault(record =>
                text.Contains(record.Label, StringComparison.OrdinalIgnoreCase)) is { } selected)
                facts = await context.For(actor.RoleCode, actor.AccountId, selected.Id, text, budget.Token, language: language);
            var destinations = JordanGuideController.Stops.Where(stop =>
                text.Contains(stop.Name, StringComparison.OrdinalIgnoreCase) || text.Contains(stop.ArabicName, StringComparison.Ordinal) ||
                earlier?.Contains(stop.Name, StringComparison.OrdinalIgnoreCase) == true ||
                earlier?.Contains(stop.ArabicName, StringComparison.Ordinal) == true);
            var guidance = new
            {
                AccountGuide = RoamlyHelp.Workspace(actor?.RoleCode, arabic),
                Destinations = actor is null || actor.RoleCode == "Traveler"
                    ? destinations.Take(5).Select(stop => new
                    {
                        Name = arabic ? stop.ArabicName : stop.Name,
                        Description = arabic ? stop.ArabicDescription : stop.Description
                    }).ToArray()
                    : null,
                DestinationNames = actor is null || actor.RoleCode == "Traveler"
                    ? JordanGuideController.Stops.Select(stop => arabic ? stop.ArabicName : stop.Name).ToArray()
                    : null,
                PreviousQuestion = earlier,
                AccountData = facts?.Facts,
                PublishedOffers = publicOffers,
                WorkspaceRecords = records.Select(record => new { record.Label, record.Status }).ToArray()
            };
            var answer = await answers.Draft(new RoleAiContext.Context(
                facts?.Task ?? "Answer questions about Jordan and how to use Roamly. For account-specific details, explain where the user can check them.",
                guidance), text, language, budget.Token);
            result = answer?.Text?.Trim();
        }
        catch (OperationCanceledException) when (budget.IsCancellationRequested && !ct.IsCancellationRequested)
        {
            // Return role help when the local model cannot answer promptly.
        }
        return Json(new
        {
            answer = result ?? RoamlyHelp.Unavailable(arabic),
            source = result is null ? "unavailable" : "ai"
        });
    }

    private async Task<Account?> Actor(CancellationToken ct)
    {
        if (await users.GetUserAsync(User) is not { } identity) return null;
        var actor = await db.Accounts.AsNoTracking().SingleOrDefaultAsync(row => row.AccountId == identity.AccountId && !row.IsSuspended, ct);
        if (actor is null || !User.IsInRole(actor.RoleCode) || identity.MustChangePassword) return null;
        if (actor.RoleCode is "Admin" or "Traveler") return actor;
        return await db.AccountReviews.Where(row => row.AccountId == actor.AccountId).OrderByDescending(row => row.CreatedUtc)
            .Select(row => row.Status).FirstOrDefaultAsync(ct) == "Approved" ? actor : null;
    }
}
