namespace Noir.Application.Abstractions;

public interface IEmailSender
{
    // Plain-text email. Implementations must not throw for an unconfigured mailbox; they log instead.
    Task SendAsync(string toEmail, string subject, string textBody, CancellationToken cancellationToken = default);
}
