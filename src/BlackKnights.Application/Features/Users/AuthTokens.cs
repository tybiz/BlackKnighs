using System.Security.Cryptography;
using BlackKnights.Application.Interfaces;
using BlackKnights.Application.Models;
using BlackKnights.Domain.Entities;
using BlackKnights.Contracts;

namespace BlackKnights.Application.Features.Users;

internal static class AuthTokens
{
    private static readonly TimeSpan AccessTokenLifetime = TimeSpan.FromMinutes(15);
    private static readonly TimeSpan RefreshTokenLifetime = TimeSpan.FromDays(30);

    public static async Task<AuthResponse> IssueAsync(User user, IJwtTokenGenerator jwtTokenGenerator,
        IRefreshTokenService refreshTokenService, CancellationToken cancellationToken)
    {
        var accessToken = jwtTokenGenerator.GenerateJwtToken(user, AccessTokenLifetime);
        var refreshToken = Convert.ToBase64String(RandomNumberGenerator.GetBytes(64));

        await refreshTokenService.StoreRefreshToken(user.Id, refreshToken,
            DateTime.UtcNow.Add(RefreshTokenLifetime), cancellationToken);
        return new AuthResponse(accessToken, refreshToken);
    }
}
