using Helpdesk.Application.Abstractions.Services;
using MailKit;
using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using MimeKit;

namespace Helpdesk.Infrastructure.Email;

public sealed class EmailOptions
{
    public const string Section = "Email";

    public string Host { get; init; } = "localhost";

    public int Port { get; init; } = 1025;

    public string From { get; init; } = "Helpdesk <no-reply@helpdesk.local>";

    /// <summary>
    /// Off on the public demo, whose host blocks outgoing SMTP: messages are then only logged.
    /// </summary>
    public bool Enabled { get; init; } = true;
}

/// <summary>
/// Sends mail over SMTP. Locally that's Mailpit, which catches everything and shows it in a web UI.
/// Email is best effort: a failure is logged and never fails the request that triggered it.
/// </summary>
internal sealed class SmtpEmailSender(IOptions<EmailOptions> options, ILogger<SmtpEmailSender> logger) : IEmailSender
{
    public async Task SendAsync(string to, string subject, string htmlBody, CancellationToken cancellationToken)
    {
        var settings = options.Value;
        if (!settings.Enabled)
        {
            logger.LogInformation("Email is turned off; not sending '{Subject}' to {Recipient}", subject, to);
            return;
        }

        var message = new MimeMessage();
        message.From.Add(MailboxAddress.Parse(settings.From));
        message.To.Add(MailboxAddress.Parse(to));
        message.Subject = subject;
        message.Body = new BodyBuilder { HtmlBody = htmlBody }.ToMessageBody();

        try
        {
            using var client = new SmtpClient();
            await client.ConnectAsync(settings.Host, settings.Port, SecureSocketOptions.None, cancellationToken);
            await client.SendAsync(new SendRequest(message), cancellationToken);
            await client.DisconnectAsync(quit: true, cancellationToken);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            logger.LogWarning(ex, "Could not send email '{Subject}' to {Recipient}", subject, to);
        }
    }
}
