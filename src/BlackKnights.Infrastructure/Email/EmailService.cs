using System.Net;
using System.Text.RegularExpressions;
using MailKit.Net.Smtp;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using MimeKit;
using BlackKnights.Application.Interfaces;
using BlackKnights.Infrastructure.Security;

namespace BlackKnights.Infrastructure.Email;

public sealed class SmtpEmailService : IEmailService
{
    private readonly EmailSettings _settings;
    private readonly int _codeLifetimeMinutes;
    private readonly ILogger<SmtpEmailService> _logger;

    public SmtpEmailService(
        IOptions<EmailSettings> options,
        IOptions<VerificationCodeSettings> codeOptions,
        ILogger<SmtpEmailService> logger)
    {
        _settings = options.Value;
        _codeLifetimeMinutes = codeOptions.Value.CodeLifetimeMinutes;
        _logger = logger;
    }

    /// <inheritdoc />
    public Task SendEmailConfirmationCodeAsync(
        string toEmail, string userName, string code, CancellationToken cancellationToken = default)
    {
        var content = EmailTemplates.EmailConfirmation(userName, code, _codeLifetimeMinutes);
        return SendAsync(toEmail, content, cancellationToken);
    }

    /// <inheritdoc />
    public Task SendPasswordResetCodeAsync(
        string toEmail, string userName, string code, CancellationToken cancellationToken = default)
    {
        var content = EmailTemplates.PasswordReset(userName, code, _codeLifetimeMinutes);
        return SendAsync(toEmail, content, cancellationToken);
    }

    /// <inheritdoc />
    public Task SendEmailChangeCodeAsync(
        string toEmail, string userName, string code, CancellationToken cancellationToken = default)
    {
        var content = EmailTemplates.EmailChange(userName, code, _codeLifetimeMinutes);
        return SendAsync(toEmail, content, cancellationToken);
    }

    private async Task SendAsync(string toEmail, EmailContent content, CancellationToken cancellationToken)
    {
        var message = new MimeMessage();
        message.From.Add(new MailboxAddress(_settings.FromName, _settings.FromAddress));
        message.To.Add(MailboxAddress.Parse(toEmail));
        message.Subject = content.Subject;
        message.Body = new BodyBuilder
        {
            HtmlBody = content.Html,
            TextBody = content.Text
        }.ToMessageBody();

        var recipient = MaskEmail(toEmail);

        try
        {
            using var client = new SmtpClient();

            await client.ConnectAsync(_settings.Host, _settings.Port, _settings.Security, cancellationToken);

            if (!string.IsNullOrWhiteSpace(_settings.Username))
            {
                await client.AuthenticateAsync(_settings.Username, _settings.Password!, cancellationToken);
            }

            await client.SendAsync(message, cancellationToken);
            await client.DisconnectAsync(true, cancellationToken);

            _logger.LogInformation("Email '{Subject}' sent to {Recipient}", content.Subject, recipient);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to send email '{Subject}' to {Recipient}", content.Subject, recipient);
            throw;
        }
    }

    // jan.kowalski@gmail.com -> j***@gmail.com
    private static string MaskEmail(string email)
    {
        var at = email.IndexOf('@');
        return at <= 0 ? "***" : $"{email[0]}***{email[at..]}";
    }
}

public static class EmailTemplates
{
    private static readonly Regex Placeholder = new(@"\{\{(\w+)\}\}", RegexOptions.Compiled);

    public static EmailContent EmailConfirmation(string userName, string code, int expiresInMinutes)
    {
        var html = Render("EmailConfirmation.html", userName, code, expiresInMinutes);

        var text =
            $"Hi {userName}!\n\n" +
            "Thanks for signing up for Black Knights! To activate your account, enter the code below in the app:\n\n" +
            $"{code}\n\n" +
            $"This code is valid for {expiresInMinutes} minutes.\n" +
            "If you didn't create an account, you can safely ignore this email.";

        return new EmailContent("Your confirmation code - Black Knights", html, text);
    }

    public static EmailContent PasswordReset(string userName, string code, int expiresInMinutes)
    {
        var html = Render("PasswordReset.html", userName, code, expiresInMinutes);

        var text =
            $"Hi {userName}!\n\n" +
            "We received a request to reset the password for your account. Enter the code below in the app:\n\n" +
            $"{code}\n\n" +
            $"This code is valid for {expiresInMinutes} minutes.\n" +
            "If you didn't request a password reset, you can ignore this email - your password will stay the same.";

        return new EmailContent("Your password reset code - Black Knights", html, text);
    }

    public static EmailContent EmailChange(string userName, string code, int expiresInMinutes)
    {
        var html = Render("EmailChange.html", userName, code, expiresInMinutes);

        var text =
            $"Hi {userName}!\n\n" +
            "We received a request to change the email address on your Black Knights account to this one. " +
            "To confirm the change, enter the code below in the app:\n\n" +
            $"{code}\n\n" +
            $"This code is valid for {expiresInMinutes} minutes.\n" +
            "If you didn't request this change, you can ignore this email - your account will keep its current address.";

        return new EmailContent("Confirm your new email address - Black Knights", html, text);
    }

    private static string Render(string templateFileName, string userName, string code, int expiresInMinutes)
    {
        var values = new Dictionary<string, string>
        {
            ["UserName"] = WebUtility.HtmlEncode(userName),
            ["Code"] = WebUtility.HtmlEncode(code),
            ["ExpiresInMinutes"] = expiresInMinutes.ToString()
        };
        
        return Placeholder.Replace(
            LoadTemplate(templateFileName),
            m => values.TryGetValue(m.Groups[1].Value, out var v) ? v : m.Value);
    }

    private static string LoadTemplate(string fileName)
    {
        var assembly = typeof(EmailTemplates).Assembly;

        var resourceName = assembly.GetManifestResourceNames()
            .FirstOrDefault(n => n.EndsWith("." + fileName, StringComparison.OrdinalIgnoreCase))
            ?? throw new FileNotFoundException(
                $"Email template '{fileName}' not found. Make sure it is marked as EmbeddedResource.");

        using var stream = assembly.GetManifestResourceStream(resourceName)!;
        using var reader = new StreamReader(stream);
        return reader.ReadToEnd();
    }
}
