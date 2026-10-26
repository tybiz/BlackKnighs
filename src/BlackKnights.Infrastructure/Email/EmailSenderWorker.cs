using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace BlackKnights.Infrastructure.Email;

// Sends the queued emails through SmtpEmailService, retrying failed ones.
public sealed class EmailSenderWorker(EmailQueue queue, SmtpEmailService smtp, ILogger<EmailSenderWorker> logger)
    : BackgroundService
{
    private static readonly TimeSpan[] RetryDelays =
        [TimeSpan.FromSeconds(5), TimeSpan.FromSeconds(30), TimeSpan.FromMinutes(2)];

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        try
        {
            await foreach (var job in queue.Reader.ReadAllAsync(stoppingToken))
                await SendAsync(job, stoppingToken);
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
        }

        // Shutting down: send what is still queued. Jobs waiting for a retry are lost.
        while (queue.Reader.TryRead(out var job))
            await SendAsync(job, CancellationToken.None);
    }

    private async Task SendAsync(EmailJob job, CancellationToken stoppingToken)
    {
        try
        {
            var send = job.Kind switch
            {
                EmailKind.Confirmation => smtp.SendEmailConfirmationCodeAsync(job.ToEmail, job.UserName, job.Code, CancellationToken.None),
                EmailKind.PasswordReset => smtp.SendPasswordResetCodeAsync(job.ToEmail, job.UserName, job.Code, CancellationToken.None),
                EmailKind.EmailChange => smtp.SendEmailChangeCodeAsync(job.ToEmail, job.UserName, job.Code, CancellationToken.None),
                _ => throw new ArgumentOutOfRangeException(nameof(job), job.Kind, "Unknown email kind")
            };
            await send;
        }
        catch (Exception) when (job.Attempt < RetryDelays.Length)
        {
            // SmtpEmailService already logged the failure; retry without blocking the next emails.
            _ = RetryLaterAsync(job with { Attempt = job.Attempt + 1 }, RetryDelays[job.Attempt], stoppingToken);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Giving up on a {Kind} email after {Attempts} attempts", job.Kind, job.Attempt + 1);
        }
    }

    private async Task RetryLaterAsync(EmailJob job, TimeSpan delay, CancellationToken stoppingToken)
    {
        try
        {
            await Task.Delay(delay, stoppingToken);
            if (!queue.TryEnqueue(job))
                logger.LogError("The email queue is full, dropping a {Kind} email retry", job.Kind);
        }
        catch (OperationCanceledException)
        {
        }
    }
}
