using System.Net.Mail;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.EntityFrameworkCore;
using Roamly.Web.Data;
using Roamly.Web.Data.Entities;
using Roamly.Web.Services.Email;

namespace Roamly.Web.Services.Auth;

public sealed class AccountMailDelivery(IServiceScopeFactory scopes, IConfiguration configuration,
    IServer server, AccountMailSignal signal,
    ILogger<AccountMailDelivery> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                // A full batch means more mail is waiting, so keep going instead of waiting for the next tick.
                while (await DeliverBatchAsync(stoppingToken) == BatchSize) { }
            }
            catch (Exception error) when (!stoppingToken.IsCancellationRequested)
            {
                logger.LogWarning("Could not process the account email queue ({ErrorType}).", error.GetType().Name);
            }
            // Codes and other account emails wake the queue at once. Everything else leaves within 15 seconds.
            await signal.WaitAsync(TimeSpan.FromSeconds(15), stoppingToken);
        }
    }

    private const int BatchSize = 20;

    // A local Site:SignInUrl that names a port nothing listens on would break every email button,
    // so local links follow the port this process is actually serving.
    private string? SiteUrl()
    {
        var configured = configuration["Site:SignInUrl"];
        if (!Uri.TryCreate(configured, UriKind.Absolute, out var site)) return configured;
        // Older settings may still name the page used before the move to MVC. Emails always open the page of today.
        site = new UriBuilder(site) { Path = "/sign-in", Query = "" }.Uri;
        if (!site.IsLoopback) return site.AbsoluteUri;
        var local = (server.Features.Get<IServerAddressesFeature>()?.Addresses ?? [])
            .Select(address => Uri.TryCreate(address, UriKind.Absolute, out var parsed) ? parsed : null)
            .Where(address => address is { IsLoopback: true }).Select(address => address!).ToList();
        if (local.Count == 0 || local.Any(address => address.Port == site.Port)) return site.AbsoluteUri;
        var actual = local.OrderBy(address => address.Scheme == Uri.UriSchemeHttp ? 0 : 1).First();
        return new UriBuilder(site) { Scheme = actual.Scheme, Port = actual.Port }.Uri.AbsoluteUri;
    }

    // Retry soon at first, then less often as the email gets older, and stop after three days.
    private static DateTime? NextAttempt(DateTime createdUtc)
    {
        var age = DateTime.UtcNow - createdUtc;
        if (age > TimeSpan.FromDays(3)) return null;
        return DateTime.UtcNow + TimeSpan.FromMinutes(Math.Clamp(age.TotalMinutes, 1, 360));
    }

    private async Task<int> DeliverBatchAsync(CancellationToken stoppingToken)
    {
        await using var scope = scopes.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<RoamlyDbContext>();
        var sender = scope.ServiceProvider.GetRequiredService<SmtpIdentityEmailSender>();
        var now = DateTime.UtcNow;
        var pending = await (
            from notice in db.Notifications.AsNoTracking()
            join account in db.Accounts.AsNoTracking() on notice.AccountId equals account.AccountId
            where notice.Channel == "Email" && notice.Status != "Sent" && notice.NextAttemptUtc <= now
            orderby notice.NextAttemptUtc
            select new { notice.Id, notice.EventKey, notice.CreatedUtc, notice.PayloadJson, account.Email,
                account.DisplayName, account.AccountId, account.IsSuspended, account.PreferredLanguage }
        ).Take(BatchSize).ToListAsync(stoppingToken);

        foreach (var item in pending)
        {
            // Reserve the row before SMTP. An interrupted attempt becomes eligible again when the reservation expires.
            var reservedUntil = DateTime.UtcNow.AddMinutes(2);
            var row = db.Notifications.Where(notice => notice.Id == item.Id);
            var claimed = await row.Where(notice => notice.Status != "Sent" && notice.NextAttemptUtc <= now)
                .ExecuteUpdateAsync(set => set.SetProperty(notice => notice.NextAttemptUtc, reservedUntil), stoppingToken);
            if (claimed == 0) continue;
            // The transfer statement already tells the partner about the money: one email for one payment.
            if (item.EventKey.StartsWith("payout:", StringComparison.Ordinal) && item.EventKey.EndsWith(":Settled", StringComparison.Ordinal))
            {
                await row.ExecuteUpdateAsync(set => set.SetProperty(notice => notice.Status, "Sent").SetProperty(notice => notice.NextAttemptUtc, (DateTime?)null), stoppingToken);
                continue;
            }

            var reserved = row.Where(notice => notice.NextAttemptUtc == reservedUntil);
            using var timeout = CancellationTokenSource.CreateLinkedTokenSource(stoppingToken);
            timeout.CancelAfter(TimeSpan.FromSeconds(25));
            try
            {
                var signInUrl = SiteUrl();
                if (WorkflowEmail.Covers(item.EventKey))
                {
                    if (item.IsSuspended)
                        throw new FormatException("The workflow recipient no longer has access.");
                    if (!Uri.TryCreate(signInUrl, UriKind.Absolute, out var workflowSite) ||
                        (workflowSite.Scheme != "https" && !(workflowSite.Scheme == "http" && workflowSite.IsLoopback)))
                        throw new InvalidOperationException("A valid Roamly site URL is required for workflow emails.");
                    var isArabic = item.PreferredLanguage == "ar";
                    var content = WorkflowEmail.Render(item.EventKey, isArabic);
                    var link = QueryHelpers.AddQueryString(workflowSite.AbsoluteUri, "next", "workflow-notifications");
                    await sender.SendAsync(item.Email, content.Subject, content.Body, timeout.Token, item.DisplayName,
                        isArabic ? "افتح إشعارات روملي" : "Open Roamly notifications", link, isArabic ? "ar" : "en", item.Id);
                }
                else
                {
                    var mail = JsonSerializer.Deserialize<AccountMailService.MailContent>(item.PayloadJson, JsonSerializerOptions.Web)
                        ?? throw new JsonException("Missing email content.");
                    var arabic = mail.Language == "ar";
                    var isCode = item.EventKey.StartsWith(EmailCodeService.EventPrefix, StringComparison.Ordinal);
                    if (isCode || item.EventKey.StartsWith("password-reset:", StringComparison.Ordinal))
                    {
                        // An old request is useless to the person, and an older code must never replace a newer one.
                        var expired = item.CreatedUtc < (isCode ? now - EmailCodeService.Lifetime : now.AddHours(-1));
                        if (item.IsSuspended || expired || (isCode && await db.Notifications.AnyAsync(other =>
                                other.AccountId == item.AccountId && other.EventKey.StartsWith(EmailCodeService.EventPrefix) &&
                                other.CreatedUtc > item.CreatedUtc, stoppingToken)))
                        {
                            await reserved.ExecuteUpdateAsync(set => set.SetProperty(notice => notice.Status, "Failed")
                                .SetProperty(notice => notice.NextAttemptUtc, (DateTime?)null), stoppingToken);
                            continue;
                        }

                        var users = scope.ServiceProvider.GetRequiredService<UserManager<RoamlyIdentityUser>>();
                        var user = await users.FindByEmailAsync(item.Email);
                        if (user is null || user.AccountId != item.AccountId)
                            throw new FormatException("The account email recipient is no longer valid.");
                        if (!Uri.TryCreate(signInUrl, UriKind.Absolute, out var site) ||
                            (site.Scheme != "https" && !(site.Scheme == "http" && site.IsLoopback)))
                            throw new InvalidOperationException("A valid Roamly site URL is required for account emails.");

                        if (isCode)
                        {
                            var otp = await scope.ServiceProvider.GetRequiredService<EmailCodeService>().IssueAsync(user);
                            var minutes = (int)EmailCodeService.Lifetime.TotalMinutes;
                            var codePage = QueryHelpers.AddQueryString(new Uri(site, "/sign-in").AbsoluteUri, "step", "code");
                            await sender.SendAsync(item.Email, arabic ? "رمز روملي" : "Your Roamly code",
                                arabic ? $"الرمز: {otp}\nصالح لمدة {minutes} دقائق ولمرة وحدة. ما تشاركه مع حدا.\nإذا ما طلبته، تجاهل الرسالة."
                                    : $"Code: {otp}\nIt works once, for {minutes} minutes. Never share it with anyone.\nIf you didn’t request it, ignore this email.",
                                timeout.Token, item.DisplayName, arabic ? "أدخل الرمز" : "Enter the code", codePage, mail.Language);
                        }
                        else
                        {
                            var token = await users.GeneratePasswordResetTokenAsync(user);
                            var code = WebEncoders.Base64UrlEncode(Encoding.UTF8.GetBytes(token));
                            var resetUrl = QueryHelpers.AddQueryString(new Uri(site, "/account/password/reset").AbsoluteUri,
                                new Dictionary<string, string?> { ["userId"] = user.Id.ToString(), ["code"] = code });
                            await sender.SendAsync(item.Email, mail.Subject, mail.Message, timeout.Token,
                                item.DisplayName, arabic ? "اختار كلمة مرور جديدة" : "Choose a new password", resetUrl, mail.Language);
                        }
                    }
                    else
                    {
                        await sender.SendAsync(item.Email, mail.Subject, mail.Message, timeout.Token,
                            item.DisplayName, arabic ? "سجّل الدخول إلى روملي" : "Sign in to Roamly", signInUrl, mail.Language);
                    }
                }
            }
            catch (Exception error) when (!stoppingToken.IsCancellationRequested &&
                error is SmtpException or InvalidOperationException or OperationCanceledException or JsonException or FormatException)
            {
                var retryAt = error is JsonException or FormatException ? null : NextAttempt(item.CreatedUtc);
                db.ChangeTracker.Clear();
                await reserved.ExecuteUpdateAsync(set => set.SetProperty(notice => notice.Status, "Failed")
                    .SetProperty(notice => notice.NextAttemptUtc, retryAt), stoppingToken);
                logger.LogWarning("Account email {NotificationId} could not be sent ({ErrorType}).", item.Id, error.GetType().Name);
                continue;
            }

            await reserved.ExecuteUpdateAsync(set => set.SetProperty(notice => notice.Status, "Sent")
                .SetProperty(notice => notice.SentUtc, DateTime.UtcNow)
                .SetProperty(notice => notice.NextAttemptUtc, (DateTime?)null), stoppingToken);
        }
        return pending.Count;
    }
}
