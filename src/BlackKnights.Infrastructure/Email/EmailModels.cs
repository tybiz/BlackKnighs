using MailKit.Security;

namespace BlackKnights.Infrastructure.Email;

public sealed class EmailSettings
{
    public const string SectionName = "Email";

    public string Host { get; set; } = "localhost";
    public int Port { get; set; } = 1025;

    public string FromAddress { get; set; } = "no-reply@blackknights.local";
    public string FromName { get; set; } = "Black Knights";

    // None / Auto / StartTls / SslOnConnect (port 465)
    public SecureSocketOptions Security { get; set; } = SecureSocketOptions.Auto;
    public string? Username { get; set; }
    public string? Password { get; set; }
}

public sealed record EmailContent(string Subject, string Html, string Text);
