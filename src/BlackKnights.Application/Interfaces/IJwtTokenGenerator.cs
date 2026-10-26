using BlackKnights.Domain.Entities;

namespace BlackKnights.Application.Interfaces;

/// <summary>Generates JWT tokens.</summary>
public interface IJwtTokenGenerator
{
    /// <summary>Generates the access token for the user.</summary>
    /// <param name="expiration">How long the token is valid.</param>
    /// <returns>The signed token.</returns>
    string GenerateJwtToken(User user, TimeSpan expiration);
}