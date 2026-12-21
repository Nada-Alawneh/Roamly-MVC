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
    RoleAiContext context, AssistantAnswers answers, IAntiforgery csrf) : Controller
{
    public sealed record Page(string Role, List<RoleAiContext.Record> Records, Guid? Selected, string? Question, string? Answer);

    [HttpGet("")]
    public async Task<IActionResult> Index(Guid? recordId, CancellationToken ct)
    {
        var actor = await Actor(ct);
        if (actor is null) return Forbid();
        var records = await context.Records(actor.RoleCode, actor.AccountId, ct);
        if (recordId != null && records.All(row => row.Id != recordId)) return NotFound();
        return View(new Page(actor.RoleCode, records, recordId, null, null));
    }

    [HttpPost("")]
    [EnableRateLimiting("roamly-ai")]
    public async Task<IActionResult> Ask(Guid? recordId, string? question, string? language, CancellationToken ct)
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
            return View("Index", new Page(actor.RoleCode, records, recordId, null, null));
        }
        var facts = await context.For(actor.RoleCode, actor.AccountId, recordId, text, ct);
        if (facts is null)
        {
            if (wantsJson) return BadRequest(new { error = "Choose a record to continue." });
            TempData["HostingError"] = "Choose a record to continue.";
            return View("Index", new Page(actor.RoleCode, records, recordId, text, null));
        }

        var answer = await answers.Draft(facts, text, language, ct);
        if (wantsJson) return answer is null
            ? StatusCode(StatusCodes.Status503ServiceUnavailable, new { error = "The AI assistant is unavailable. You can continue manually." })
            : Json(new { answer = answer.Text });
        if (answer?.Text?.Trim() is not { Length: > 0 and <= 3200 })
            TempData["HostingError"] = "The AI assistant is unavailable. You can continue manually.";
        return View("Index", new Page(actor.RoleCode, records, recordId, text,
            answer?.Text?.Trim() is { Length: > 0 and <= 3200 } result ? result : null));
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
        var arabic = language == "ar";
        if (RoamlyHelp.Find(actor?.RoleCode, text, arabic) is { } help)
            return Json(new { answer = help, source = "guide" });
        using var budget = CancellationTokenSource.CreateLinkedTokenSource(ct);
        budget.CancelAfter(TimeSpan.FromSeconds(25));
        string? result = null;
        try
        {
            var facts = actor?.RoleCode == "Traveler"
                ? await context.For(actor.RoleCode, actor.AccountId, null, text, budget.Token, earlier)
                : null;
            var guidance = new
            {
                AccountGuide = RoamlyHelp.Workspace(actor?.RoleCode, arabic),
                Destinations = actor is null || actor.RoleCode == "Traveler"
                    ? JordanGuideController.Stops.Select(stop => new { stop.Name, stop.ArabicName, stop.Description, stop.ArabicDescription })
                    : null,
                PreviousQuestion = earlier,
                AccountData = facts?.Facts,
                WorkspaceRecords = actor is not null && actor.RoleCode != "Traveler"
                    ? (await context.Records(actor.RoleCode, actor.AccountId, budget.Token)).Take(8)
                        .Select(record => new { record.Label, record.Status }).ToArray()
                    : null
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
