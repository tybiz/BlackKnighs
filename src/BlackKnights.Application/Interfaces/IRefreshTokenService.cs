namespace BlackKnights.Application.Interfaces;

/// <summary>Stores refresh tokens.</summary>
public interface IRefreshTokenService
{
    /// <summary>Stores the refresh token for the user.</summary>
    /// <param name="expirationDate">When the token expires (UTC).</param>
    public Task StoreRefreshToken(Guid userId, string refreshToken, DateTime expirationDate, CancellationToken cancellationToken);
    /// <summary>Gets the user id of the refresh token, or null.</summary>
    /// <returns>The user id, or null if the token is invalid or expired.</returns>
    public Task<Guid?> ValidateRefreshToken(string refreshToken, CancellationToken cancellationToken);
    /// <summary>Revokes the refresh token.</summary>
    public Task Revoke(string refreshToken, CancellationToken cancellationToken);
    /// <summary>Revokes all refresh tokens of the user.</summary>
    public Task RevokeAllForUser(Guid userId, CancellationToken cancellationToken);
}