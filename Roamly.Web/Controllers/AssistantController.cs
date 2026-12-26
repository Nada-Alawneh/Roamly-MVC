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
    RoleAiContext context, AssistantAnswers answers, IAntiforgery csrf, RoleAnswers direct, LiveAnswers live) : Controller
{
    public sealed record Page(string Role, string Name, IReadOnlyList<RoleAiContext.Record> Records, Guid? Selected,
        IReadOnlyList<ChatRow> Chats, Guid? Chat, IReadOnlyList<AssistantMessage> Messages);
    public sealed record ChatRow(Guid Id, string Title, DateTime UpdatedUtc);
    private const int KeptChats = 60;

    [HttpGet("")]
    public async Task<IActionResult> Index(Guid? recordId, Guid? chat, CancellationToken ct)
    {
        var actor = await Actor(ct);
        if (actor is null) return Forbid();
        var records = await context.Records(actor.RoleCode, actor.AccountId, ct);
        if (recordId != null && records.All(row => row.Id != recordId)) return NotFound();
        if (chat != null && !await db.AssistantChats.AnyAsync(row => row.Id == chat && row.AccountId == actor.AccountId, ct)) return NotFound();
        var chats = await db.AssistantChats.AsNoTracking().Where(row => row.AccountId == actor.AccountId)
            .OrderByDescending(row => row.UpdatedUtc).Take(KeptChats).Select(row => new ChatRow(row.Id, row.Title, row.UpdatedUtc)).ToListAsync(ct);
        var messages = chat == null ? [] : await db.AssistantMessages.AsNoTracking().Where(row => row.ChatId == chat)
            .OrderBy(row => row.Id).ToListAsync(ct);
        return View(new Page(actor.RoleCode, actor.DisplayName, records, recordId, chats, chat, messages));
    }

    [HttpPost("")]
    [EnableRateLimiting("roamly-ai")]
    public async Task<IActionResult> Ask(Guid? recordId, string? question, string? language, Guid? chatId, CancellationToken ct)
    {
        var actor = await Actor(ct);
        if (actor is null) return Forbid();
        var records = await context.Records(actor.RoleCode, actor.AccountId, ct);
        if (recordId != null && records.All(row => row.Id != recordId)) return NotFound();
        var wantsJson = Request.GetTypedHeaders().Accept?.Any(value => value.MediaType == "application/json") == true;
        if (question?.Trim() is not { Length: > 0 and <= 700 } text)
        {
            const string error = "Enter a question of up to 700 characters.";
            if (wantsJson) return BadRequest(new { error });
            TempData["HostingError"] = error;
            return RedirectToAction(nameof(Index), new { chat = chatId });
        }
        AssistantChat? chat = null;
        if (chatId != null)
        {
            chat = await db.AssistantChats.SingleOrDefaultAsync(row => row.Id == chatId && row.AccountId == actor.AccountId, ct);
            if (chat is null) return NotFound();
        }
        var history = chat is null ? [] : (await db.AssistantMessages.AsNoTracking().Where(row => row.ChatId == chat.Id)
            .OrderByDescending(row => row.Id).Take(6).ToListAsync(ct)).OrderBy(row => row.Id).ToList();
        var (reply, hotelArea) = await Reply(actor, text, recordId, language == "ar", history, ct);
        if (reply is null)
        {
            const string unavailable = "The AI assistant is unavailable. You can continue manually.";
            if (wantsJson) return StatusCode(StatusCodes.Status503ServiceUnavailable, new { error = unavailable });
            TempData["HostingError"] = unavailable;
            return RedirectToAction(nameof(Index), new { chat = chatId });
        }
        if (chat is null)
        {
            // The oldest conversations make room, so an account never grows without limit.
            // Deleted by query, so two questions sent at once do not clash over the same old chat.
            await db.AssistantChats.Where(row => row.AccountId == actor.AccountId)
                .OrderByDescending(row => row.UpdatedUtc).Skip(KeptChats - 1).ExecuteDeleteAsync(ct);
            var title = text.ReplaceLineEndings(" ");
            chat = new AssistantChat { Id = Guid.NewGuid(), AccountId = actor.AccountId, Title = title.Length > 60 ? title[..60] + "…" : title };
            db.AssistantChats.Add(chat);
        }
        chat.UpdatedUtc = DateTime.UtcNow;
        db.AssistantMessages.Add(new AssistantMessage { ChatId = chat.Id, FromUser = true, Text = text });
        db.AssistantMessages.Add(new AssistantMessage { ChatId = chat.Id, Text = reply, HotelArea = hotelArea });
        await db.SaveChangesAsync(ct);
        return wantsJson ? Json(new { answer = reply, hotelArea, chatId = chat.Id, title = chat.Title, actions = RoleActions.Links(actor.RoleCode, text) })
            : RedirectToAction(nameof(Index), new { chat = chat.Id });
    }

    [HttpPost("chats/{id:guid}/rename")]
    public async Task<IActionResult> Rename(Guid id, string? title, CancellationToken ct)
    {
        var actor = await Actor(ct);
        if (actor is null) return Forbid();
        if (title?.Trim() is not { Length: > 0 and <= 80 } name) return BadRequest();
        return await db.AssistantChats.Where(row => row.Id == id && row.AccountId == actor.AccountId)
            .ExecuteUpdateAsync(set => set.SetProperty(row => row.Title, name), ct) == 1 ? NoContent() : NotFound();
    }

    [HttpPost("chats/{id:guid}/delete")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct)
    {
        var actor = await Actor(ct);
        if (actor is null) return Forbid();
        return await db.AssistantChats.Where(row => row.Id == id && row.AccountId == actor.AccountId)
            .ExecuteDeleteAsync(ct) == 1 ? NoContent() : NotFound();
    }

    private async Task<(string? Text, string? HotelArea)> Reply(Account actor, string text, Guid? recordId, bool arabic,
        IReadOnlyList<AssistantMessage> history, CancellationToken ct)
    {
        var language = arabic ? "ar" : "en";
        var earlier = history.LastOrDefault(row => row.FromUser)?.Text;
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
            return (area is null
                ? (arabic ? "اكتب اسم المكان، مثل: فنادق قريبة من البتراء." : "Name the place, for example: hotels near Petra.")
                : (arabic ? "هاي الفنادق القريبة على الخريطة. الأسعار بتفتح من Google للعرض بس، وتأكيد الغرف مع الفندق." :
                    "These are the nearby hotels on the map. Google shows their prices for reference; confirm rooms with the hotel."), area);
        }

        if (actor.RoleCode != "Admin" && RoleAnswers.AsksForOthers(text))
            return (arabic ? "بقدر أعرض بس سجلات حسابك. بيانات الحسابات الثانية مش متاحة إلك."
                : "I can only show your own account's records. Other accounts' data is not available to you.", null);
        if (Knowledge.Find(actor.RoleCode, text, arabic) is { } known) return (known, null);
        if (ReadyTexts.Find(actor.RoleCode, text, arabic) is { } ready) return (ready, null);
        if (await live.Find(actor.RoleCode, actor.AccountId, text, arabic, ct) is { } worked) return (worked, null);
        if (actor.RoleCode == "Agency" && await direct.Program(actor.AccountId, text, arabic, ct) is { } program) return (program, null);
        // A request to write something goes to the model; a plain question about records gets the exact records.
        var writing = new[] { "write", "draft", "improve", "suggest", "plan", "describe", "اكتب", "صيغ", "حسّن", "حسن", "اقترح", "رتّب", "رتب", "خطط", "خطّط", "اوصف", "أوصف" }
            .Any(word => text.Contains(word, StringComparison.OrdinalIgnoreCase));
        if (!writing)
        {
            if (actor.RoleCode == "Traveler" && await context.OffersToBook(text, arabic, ct) is { } open) return (open, null);
            if (RoleActions.Steps(actor.RoleCode, text, arabic) is { } steps) return (steps, null);
            if (actor.RoleCode == "Traveler" && RoleAnswers.Place(text, arabic) is { } place) return (place, null);
            if (await direct.Find(actor.RoleCode, actor.AccountId, text, recordId != null, arabic, ct) is { } exact) return (exact, null);
        }

        var record = recordId != null || actor.RoleCode == "Traveler"
            ? await context.For(actor.RoleCode, actor.AccountId, recordId, text, ct, earlier, language) : null;
        var facts = new RoleAiContext.Context(record?.Task ?? "Help with the question using the workspace records below.",
            new
            {
                Record = record?.Facts,
                Workspace = await context.Snapshot(actor.RoleCode, actor.AccountId, arabic, ct),
                Menu = RoamlyHelp.Workspace(actor.RoleCode, arabic),
                Conversation = history.Select(row => new { Who = row.FromUser ? "user" : "assistant", Text = row.Text.Length > 500 ? row.Text[..500] : row.Text })
            }, record?.RecordSummary);

        AssistantAnswers.Answer? answer = null;
        using (var answerTime = CancellationTokenSource.CreateLinkedTokenSource(ct))
        {
            answerTime.CancelAfter(TimeSpan.FromSeconds(100));
            try { answer = await answers.Draft(facts, text, language, answerTime.Token, actor.RoleCode); }
            catch (OperationCanceledException) when (!ct.IsCancellationRequested && answerTime.IsCancellationRequested) { }
        }
        if (answer is null && facts.RecordSummary is { } summary)
            return (arabic ? $"ملخّص السجل عند تعذّر ردّ المساعد: {summary}" : $"Record summary while the assistant is unavailable: {summary}", null);
        return (answer?.Text?.Trim() is { Length: > 0 and <= 4000 } value ? value : null, null);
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
        var actions = RoleActions.Links(actor?.RoleCode ?? "Traveler", text);
        var who = actor?.RoleCode ?? "Guest";
        if (Knowledge.Find(who, text, arabic) is { } known)
            return Json(new { answer = known, source = "guide", actions });
        if (await live.Find(who, actor?.AccountId ?? Guid.Empty, text, arabic, ct) is { } worked)
            return Json(new { answer = worked, source = "records", actions });
        if ((actor is null || actor.RoleCode == "Traveler") && RoleAnswers.Place(text, arabic) is { } place)
            return Json(new { answer = place, source = "guide" });
        if (ReadyTexts.Find(actor?.RoleCode ?? "Traveler", text, arabic) is { } ready)
            return Json(new { answer = ready, source = "guide", actions });
        if ((actor is null || actor.RoleCode == "Traveler") && await context.OffersToBook(text, arabic, ct) is { } open)
            return Json(new { answer = open, source = "records", actions });
        if (RoleActions.Steps(actor?.RoleCode ?? "Traveler", text, arabic) is { } steps)
            return Json(new { answer = steps, source = "guide", actions });
        // Signed-in users get their own records; visitors get the published catalog only.
        if (await direct.Find(actor?.RoleCode ?? "Traveler", actor?.AccountId ?? Guid.Empty, text, false, arabic, ct) is { } exact)
        {
            var catalogQuestion = text.Contains("package", StringComparison.OrdinalIgnoreCase) ||
                text.Contains("services", StringComparison.OrdinalIgnoreCase) || text.Contains("experience", StringComparison.OrdinalIgnoreCase) || text.Contains("offer", StringComparison.OrdinalIgnoreCase) || text.Contains("تجارب") || text.Contains("عروض") || text.Contains("باق") || text.Contains("خدمات");
            var namesPlace = Roamly.Web.Services.Itineraries.JordanStops.NamedIn(text).Any() || JordanGuideController.Stops.Any(stop => text.Contains(stop.Name, StringComparison.OrdinalIgnoreCase) ||
                text.Contains(stop.ArabicName, StringComparison.Ordinal));
            if (actor is null && !catalogQuestion)
                return Json(new { answer = arabic ? "سجّل الدخول عشان أعرض حجوزاتك وفواتيرك ورحلاتك."
                    : "Sign in to see your bookings, invoices and saved trips.", source = "guide" });
            if (!namesPlace)
                return Json(new { answer = exact, source = "records", actions });
        }
        using var budget = CancellationTokenSource.CreateLinkedTokenSource(ct);
        budget.CancelAfter(TimeSpan.FromSeconds(90));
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
                guidance), text, language, budget.Token, actor?.RoleCode);
            result = answer?.Text?.Trim();
        }
        catch (OperationCanceledException) when (budget.IsCancellationRequested && !ct.IsCancellationRequested)
        {
            // Return role help when the local model cannot answer promptly.
        }
        return Json(new
        {
            answer = result ?? RoamlyHelp.Unavailable(arabic),
            source = result is null ? "unavailable" : "ai",
            actions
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
