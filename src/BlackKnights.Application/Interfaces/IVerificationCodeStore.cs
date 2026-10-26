using BlackKnights.Application.Models;

namespace BlackKnights.Application.Interfaces;

/// <summary>Stores verification codes.</summary>
public interface IVerificationCodeStore
{
    /// <summary>Creates a new code and replaces the old one.</summary>
    /// <returns>The code, or null during the resend cooldown.</returns>
    Task<string?> CreateAsync(Guid userId, VerificationPurpose purpose, CancellationToken cancellationToken);
    
    /// <summary>Checks the code.</summary>
    /// <returns>True if the code was correct; the code is then used up.</returns>
    Task<bool> VerifyAsync(Guid userId, VerificationPurpose purpose, string code, CancellationToken cancellationToken);
}
