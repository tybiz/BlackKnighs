using BlackKnights.Application.Interfaces;
using StackExchange.Redis;

namespace BlackKnights.Infrastructure.Security;

public class RedisRefreshTokenService(IConnectionMultiplexer connectionMultiplexer) : IRefreshTokenService
{
    private readonly IDatabase _db = connectionMultiplexer.GetDatabase();

    /// <inheritdoc />
    public async Task StoreRefreshToken(Guid userId, string refreshToken, DateTime expirationDate, CancellationToken cancellationToken)
    {
        var ttl = expirationDate - DateTime.UtcNow;

        if (ttl <= TimeSpan.Zero)
            throw new ArgumentException("Expiration date must be in the future.");

        await _db.StringSetAsync(TokenKey(refreshToken), userId.ToString(), ttl);
        await _db.SetAddAsync($"user_tokens:{userId}", refreshToken);
    }

    /// <inheritdoc />
    public async Task<Guid?> ValidateRefreshToken(string refreshToken, CancellationToken cancellationToken)
    {
        var value = await _db.StringGetAsync(TokenKey(refreshToken));

        if (!value.HasValue)
            return null;

        return Guid.TryParse((string?)value, out var userId) ? userId : (Guid?)null;
    }

    /// <inheritdoc />
    public async Task Revoke(string refreshToken, CancellationToken cancellationToken)
    {
        var value = await _db.StringGetAsync(TokenKey(refreshToken));
        await _db.KeyDeleteAsync(TokenKey(refreshToken));

        if (value.HasValue && Guid.TryParse((string?)value, out var userId))
        {
            await _db.SetRemoveAsync($"user_tokens:{userId}", refreshToken);
        }
    }

    /// <inheritdoc />
    public async Task RevokeAllForUser(Guid userId, CancellationToken cancellationToken)
    {
        var userTokensKey = $"user_tokens:{userId}";
        var tokens = await _db.SetMembersAsync(userTokensKey);
        if (tokens.Length > 0)
        {
            var keys = tokens.Select(t => (RedisKey)TokenKey((string)t!)).Concat([userTokensKey]).ToArray();
            await _db.KeyDeleteAsync(keys);
        }
        else
        {
            await _db.KeyDeleteAsync(userTokensKey);
        }
    }

    private static string TokenKey(string refreshToken) => $"refresh:{refreshToken}";
}