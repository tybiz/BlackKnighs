using Microsoft.Extensions.Logging;
using BlackKnights.Application.Interfaces;

namespace BlackKnights.Infrastructure.Email;

// Only queues the email; EmailSenderWorker sends it, so requests don't wait for SMTP.
public sealed class QueuedEmailService(EmailQueue queue, ILogger<QueuedEmailService> logger) : IEmailService
{
    /// <inheritdoc />
    public Task SendEmailConfirmationCodeAsync(string toEmail, string userName, string code,
        CancellationToken cancellationToken = default)
        => Enqueue(new EmailJob(EmailKind.Confirmation, toEmail, userName, code));

    /// <inheritdoc />
    public Task SendPasswordResetCodeAsync(string toEmail, string userName, string code,
        CancellationToken cancellationToken = default)
        => Enqueue(new EmailJob(EmailKind.PasswordReset, toEmail, userName, code));

    /// <inheritdoc />
    public Task SendEmailChangeCodeAsync(string toEmail, string userName, string code,
        CancellationToken cancellationToken = default)
        => Enqueue(new EmailJob(EmailKind.EmailChange, toEmail, userName, code));

    private Task Enqueue(EmailJob job)
    {
        if (!queue.TryEnqueue(job))
            logger.LogError("The email queue is full, dropping a {Kind} email", job.Kind);

        return Task.CompletedTask;
    }
}
