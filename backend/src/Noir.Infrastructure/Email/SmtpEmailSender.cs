using System.Net;
using System.Net.Mail;
using Microsoft.Extensions.Logging;
using Noir.Application.Abstractions;

namespace Noir.Infrastructure.Email;

public sealed record EmailSettings(string? Host, int Port, string? User, string? Password, string? From);

// Sends through any SMTP mailbox (for Gmail: smtp.gmail.com, port 587, and an App Password).
// Without Email:Password the message is only logged, so local development works with no mailbox.
public sealed class SmtpEmailSender : IEmailSender
{
    private readonly EmailSettings _settings;
    private readonly ILogger<SmtpEmailSender> _logger;

    public SmtpEmailSender(EmailSettings settings, ILogger<SmtpEmailSender> logger)
    {
        _settings = settings;
        _logger = logger;
    }

    public async Task SendAsync(string toEmail, string subject, string textBody, CancellationToken cancellationToken = default)
    {
        string? user = _settings.User;
        string? password = _settings.Password;

        if (string.IsNullOrWhiteSpace(user) || string.IsNullOrWhiteSpace(password))
        {
            _logger.LogWarning("Email is not configured (Email:User / Email:Password). Message to {To}, subject '{Subject}':\n{Body}",
                toEmail, subject, textBody);
            return;
        }

        string host = string.IsNullOrWhiteSpace(_settings.Host) ? "smtp.gmail.com" : _settings.Host;
        int port = _settings.Port > 0 ? _settings.Port : 587;
        string from = string.IsNullOrWhiteSpace(_settings.From) ? user : _settings.From;

        try
        {
            using var client = new SmtpClient(host, port)
            {
                EnableSsl = true,
                Credentials = new NetworkCredential(user, password)
            };

            using var message = new MailMessage(new MailAddress(from, "RΛZZMN"), new MailAddress(toEmail))
            {
                Subject = subject,
                Body = textBody,
                IsBodyHtml = false
            };

            await client.SendMailAsync(message, cancellationToken);
        }
        catch (Exception ex)
        {
            // The caller must not learn (or fail) because of the mailbox; the error is in the log.
            _logger.LogError(ex, "Could not send email to {To}.", toEmail);
        }
    }
}
