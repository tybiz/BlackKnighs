namespace BlackKnights.Infrastructure.Security;

public sealed class VerificationCodeSettings
{
    public const string SectionName = "Verification";

    public int CodeLength { get; set; } = 6;
    public int CodeLifetimeMinutes { get; set; } = 15;
    public int MaxAttempts { get; set; } = 5;
    public int ResendCooldownSeconds { get; set; } = 60;
}
