using System.Net;
using System.Net.Mail;
using System.Net.Mime;
using System.Text;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;
using Roamly.Web.Data.Entities;

namespace Roamly.Web.Services.Email;

public sealed class SmtpIdentityEmailSender(IOptions<SmtpOptions> options)
    : IEmailSender<RoamlyIdentityUser>
{
    public Task SendConfirmationLinkAsync(RoamlyIdentityUser user, string email, string confirmationLink) =>
        SendAsync(email, "Confirm your Roamly email", "Confirm your email address to finish setting up your account.",
            actionLabel: "Confirm email", actionUrl: confirmationLink);

    public Task SendPasswordResetLinkAsync(RoamlyIdentityUser user, string email, string resetLink) =>
        SendAsync(email, "Reset your Roamly password", "Use the link below to choose a new password for your account.",
            actionLabel: "Reset password", actionUrl: resetLink);

    public Task SendPasswordResetCodeAsync(RoamlyIdentityUser user, string email, string resetCode) =>
        SendAsync(email, "Your Roamly password reset code", $"Your password reset code is {resetCode}.");

    public async Task SendAsync(string email, string subject, string body, CancellationToken cancellationToken = default,
        string? name = null, string? actionLabel = null, string? actionUrl = null, string? language = null, Guid? deliveryId = null)
    {
        var smtp = options.Value;
        if (string.IsNullOrWhiteSpace(smtp.Host) || !MailAddress.TryCreate(smtp.FromAddress, out _))
            throw new InvalidOperationException("Roamly SMTP requires a host and a valid sender address.");

        using var message = new MailMessage
        {
            From = new MailAddress(smtp.FromAddress, smtp.FromName),
            Subject = subject,
            Body = string.Join("\n\n", new[] { subject, name is null ? null : $"{(language == "ar" ? "أهلًا" : "Hi")} {name}{(language == "ar" ? "،" : ",")}", body, actionUrl }
                .Where(part => !string.IsNullOrWhiteSpace(part))),
            BodyEncoding = Encoding.UTF8
        };
        message.AlternateViews.Add(AlternateView.CreateAlternateViewFromString(
            RoamlyEmailTemplate.Render(subject, body, name, actionLabel, actionUrl, language), Encoding.UTF8, MediaTypeNames.Text.Html));
        message.To.Add(email);
        if (deliveryId is Guid id)
            message.Headers.Add("Message-ID", $"<{id:N}@{message.From.Host}>");

        using var client = new SmtpClient(smtp.Host, smtp.Port)
        {
            EnableSsl = smtp.EnableStartTls,
            UseDefaultCredentials = false
        };
        if (!string.IsNullOrWhiteSpace(smtp.UserName))
            client.Credentials = new NetworkCredential(smtp.UserName, smtp.Password);
        await client.SendMailAsync(message, cancellationToken);
    }
}
