namespace BlackKnights.Application.Interfaces;

/// <summary>Sends emails.</summary>
public interface IEmailService
{
    /// <summary>Sends the email confirmation code.</summary>
    Task SendEmailConfirmationCodeAsync(
        string toEmail,
        string userName,
        string code,
        CancellationToken cancellationToken = default);
    
    /// <summary>Sends the password reset code.</summary>
    Task SendPasswordResetCodeAsync(
        string toEmail,
        string userName,
        string code,
        CancellationToken cancellationToken = default);

    /// <summary>Sends the email change code.</summary>
    Task SendEmailChangeCodeAsync(
        string toEmail,
        string userName,
        string code,
        CancellationToken cancellationToken = default);
}
