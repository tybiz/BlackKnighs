using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Options;
using BlackKnights.Application.Interfaces;
using BlackKnights.Application.Models;
using StackExchange.Redis;

namespace BlackKnights.Infrastructure.Security;

// verify:{purpose}:{userId}          -> hash { hash, attempts }, TTL = CodeLifetimeMinutes
// verify_cooldown:{purpose}:{userId} -> "1", TTL = ResendCooldownSeconds
public class RedisVerificationCodeStore(
    IConnectionMultiplexer connectionMultiplexer,
    IVerificationCodeGenerator generator,
    IOptions<VerificationCodeSettings> options) : IVerificationCodeStore
{
    private const string HashField = "hash";
    private const string AttemptsField = "attempts";

    private readonly IDatabase _db = connectionMultiplexer.GetDatabase();
    private readonly VerificationCodeSettings _settings = options.Value;

    /// <inheritdoc />
    public async Task<string?> CreateAsync(Guid userId, VerificationPurpose purpose, CancellationToken cancellationToken)
    {
        var cooldown = TimeSpan.FromSeconds(_settings.ResendCooldownSeconds);
        if (!await _db.StringSetAsync(CooldownKey(userId, purpose), 1, cooldown, When.NotExists))
            return null;

        var code = generator.Generate(_settings.CodeLength);
        var key = CodeKey(userId, purpose);

        var tran = _db.CreateTransaction();
        _ = tran.HashSetAsync(key, [new(HashField, Hash(userId, purpose, code)), new(AttemptsField, 0)]);
        _ = tran.KeyExpireAsync(key, TimeSpan.FromMinutes(_settings.CodeLifetimeMinutes));
        await tran.ExecuteAsync();

        return code;
    }

    /// <inheritdoc />
    public async Task<bool> VerifyAsync(Guid userId, VerificationPurpose purpose, string code, CancellationToken cancellationToken)
    {
        var key = CodeKey(userId, purpose);
        
        var tran = _db.CreateTransaction();
        tran.AddCondition(Condition.KeyExists(key));
        var attemptsTask = tran.HashIncrementAsync(key, AttemptsField);
        var storedTask = tran.HashGetAsync(key, HashField);
        if (!await tran.ExecuteAsync())
            return false;

        var attempts = await attemptsTask;
        var stored = (byte[]?)await storedTask;

        if (attempts > _settings.MaxAttempts || stored is null)
        {
            await _db.KeyDeleteAsync(key);
            return false;
        }

        if (!CryptographicOperations.FixedTimeEquals(stored, Hash(userId, purpose, code)))
        {
            if (attempts >= _settings.MaxAttempts)
                await _db.KeyDeleteAsync(key);
            return false;
        }
        
        return await _db.KeyDeleteAsync(key);
    }

    private static string CodeKey(Guid userId, VerificationPurpose purpose) => $"verify:{purpose}:{userId}";

    private static string CooldownKey(Guid userId, VerificationPurpose purpose) => $"verify_cooldown:{purpose}:{userId}";

    private static byte[] Hash(Guid userId, VerificationPurpose purpose, string code)
        => SHA256.HashData(Encoding.UTF8.GetBytes($"{purpose}:{userId}:{code}"));
}
