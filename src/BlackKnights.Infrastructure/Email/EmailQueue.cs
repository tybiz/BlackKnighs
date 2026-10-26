using System.Threading.Channels;

namespace BlackKnights.Infrastructure.Email;

public enum EmailKind { Confirmation, PasswordReset, EmailChange }

public sealed record EmailJob(EmailKind Kind, string ToEmail, string UserName, string Code, int Attempt = 0);

// In-memory: jobs still waiting when the app stops are lost (codes can be resent).
public sealed class EmailQueue
{
    private readonly Channel<EmailJob> _channel = Channel.CreateBounded<EmailJob>(
        new BoundedChannelOptions(1000) { FullMode = BoundedChannelFullMode.Wait, SingleReader = true });

    public ChannelReader<EmailJob> Reader => _channel.Reader;

    /// <returns>False when the queue is full.</returns>
    public bool TryEnqueue(EmailJob job) => _channel.Writer.TryWrite(job);
}
