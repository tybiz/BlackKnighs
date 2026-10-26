namespace BlackKnights.Domain.Exceptions;

public static class ErrorCodes
{
    public const string ValidationFailed = "validation_failed";
    public const string EmailNotConfirmed = "email_not_confirmed";
    public const string NoPendingEmailChange = "no_pending_email_change";
    public const string InvalidVerificationCode = "invalid_verification_code";
}
