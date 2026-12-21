using System.Net.Mail;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.EntityFrameworkCore;
using Roamly.Web.Data;
using Roamly.Web.Data.Entities;
using Roamly.Web.Services.Email;

namespace Roamly.Web.Services.Auth;

public sealed class AccountMailDelivery(IServiceScopeFactory scopes, IConfiguration configuration,
    ILogger<AccountMailDelivery> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(15));
        do
        {
            try
            {
                await DeliverBatchAsync(stoppingToken);
            }
            catch (Exception error) when (!stoppingToken.IsCancellationRequested)
            {
                logger.LogWarning("Could not process the account email queue ({ErrorType}).", error.GetType().Name);
            }
        } while (await timer.WaitForNextTickAsync(stoppingToken));
    }

    private async Task DeliverBatchAsync(CancellationToken stoppingToken)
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
        ).Take(20).ToListAsync(stoppingToken);

        foreach (var item in pending)
        {
            // Reserve the row before SMTP. An interrupted attempt becomes eligible again when the reservation expires.
            var reservedUntil = DateTime.UtcNow.AddMinutes(2);
            var row = db.Notifications.Where(notice => notice.Id == item.Id);
            var claimed = await row.Where(notice => notice.Status != "Sent" && notice.NextAttemptUtc <= now)
                .ExecuteUpdateAsync(set => set.SetProperty(notice => notice.NextAttemptUtc, reservedUntil), stoppingToken);
            if (claimed == 0) continue;

            var reserved = row.Where(notice => notice.NextAttemptUtc == reservedUntil);
            using var timeout = CancellationTokenSource.CreateLinkedTokenSource(stoppingToken);
            timeout.CancelAfter(TimeSpan.FromSeconds(25));
            try
            {
                var signInUrl = configuration["Site:SignInUrl"];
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
                    var verify = item.EventKey.StartsWith("email-verify:", StringComparison.Ordinal);
                    if (verify || item.EventKey.StartsWith("password-reset:", StringComparison.Ordinal))
                    {
                        if (item.IsSuspended || item.CreatedUtc < now.AddHours(-1))
                        {
                            await reserved.ExecuteUpdateAsync(set => set.SetProperty(notice => notice.Status, "Failed")
                                .SetProperty(notice => notice.NextAttemptUtc, (DateTime?)null), stoppingToken);
                            continue;
                        }

                        var users = scope.ServiceProvider.GetRequiredService<UserManager<RoamlyIdentityUser>>();
                        var user = await users.FindByEmailAsync(item.Email);
                        if (user is null || user.AccountId != item.AccountId)
                            throw new FormatException("Password recovery recipient is no longer valid.");
                        if (!Uri.TryCreate(signInUrl, UriKind.Absolute, out var site) ||
                            (site.Scheme != "https" && !(site.Scheme == "http" && site.IsLoopback)))
                            throw new InvalidOperationException("A valid Roamly site URL is required for password recovery.");

                        if (verify && user.EmailConfirmed)
                        {
                            await reserved.ExecuteUpdateAsync(set => set.SetProperty(notice => notice.Status, "Failed")
                                .SetProperty(notice => notice.NextAttemptUtc, (DateTime?)null), stoppingToken);
                            continue;
                        }

                        var token = verify ? await users.GenerateEmailConfirmationTokenAsync(user) : await users.GeneratePasswordResetTokenAsync(user);
                        var code = WebEncoders.Base64UrlEncode(Encoding.UTF8.GetBytes(token));
                        var resetUrl = QueryHelpers.AddQueryString(new Uri(site, verify ? "/account/email/verify" : "/account/password/reset").AbsoluteUri,
                            new Dictionary<string, string?> { ["userId"] = user.Id.ToString(), ["code"] = code });
                        await sender.SendAsync(item.Email, mail.Subject, mail.Message, timeout.Token,
                            item.DisplayName, verify ? (arabic ? "أكّد بريدك الإلكتروني" : "Verify email address") :
                                (arabic ? "اختار كلمة مرور جديدة" : "Choose a new password"), resetUrl, mail.Language);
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
                var retryAt = error is JsonException or FormatException ? (DateTime?)null : DateTime.UtcNow.AddMinutes(5);
                await reserved.ExecuteUpdateAsync(set => set.SetProperty(notice => notice.Status, "Failed")
                    .SetProperty(notice => notice.NextAttemptUtc, retryAt), stoppingToken);
                logger.LogWarning("Account email {NotificationId} could not be sent ({ErrorType}).", item.Id, error.GetType().Name);
                continue;
            }

            await reserved.ExecuteUpdateAsync(set => set.SetProperty(notice => notice.Status, "Sent")
                .SetProperty(notice => notice.SentUtc, DateTime.UtcNow)
                .SetProperty(notice => notice.NextAttemptUtc, (DateTime?)null), stoppingToken);
        }
    }
}
