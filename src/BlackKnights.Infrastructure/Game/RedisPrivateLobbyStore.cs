using System.Security.Cryptography;
using System.Text.Json;
using BlackKnights.Application.Interfaces;
using StackExchange.Redis;

namespace BlackKnights.Infrastructure.Game;

/// <summary>A code key (code → lobby) and a host key (host → code), both with the lobby lifetime.</summary>
public sealed class RedisPrivateLobbyStore(IConnectionMultiplexer redis) : IPrivateLobbyStore
{
    // No 0/O, 1/I: codes are typed in by hand.
    private const string CodeAlphabet = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789";
    private const int CodeLength = 6;

    private readonly IDatabase _db = redis.GetDatabase();

    /// <inheritdoc />
    public async Task<PrivateLobby?> TryCreateAsync(Guid hostId, string knightId, TimeSpan lifetime, CancellationToken cancellationToken)
    {
        for (var attempt = 0; attempt < 5; attempt++)
        {
            var lobby = new PrivateLobby(GenerateCode(), hostId, knightId);
            var tx = _db.CreateTransaction();
            tx.AddCondition(Condition.KeyNotExists(HostKey(hostId)));
            tx.AddCondition(Condition.KeyNotExists(CodeKey(lobby.Code)));
            _ = tx.StringSetAsync(CodeKey(lobby.Code), JsonSerializer.Serialize(lobby), lifetime);
            _ = tx.StringSetAsync(HostKey(hostId), lobby.Code, lifetime);
            if (await tx.ExecuteAsync())
                return lobby;
            if (await _db.KeyExistsAsync(HostKey(hostId)))
                return null;
            // Code collision: try another one.
        }
        throw new InvalidOperationException("Could not generate a unique lobby code.");
    }

    /// <inheritdoc />
    public async Task<PrivateLobby?> FindAsync(string code, CancellationToken cancellationToken)
    {
        var json = await _db.StringGetAsync(CodeKey(code));
        return json.IsNull ? null : JsonSerializer.Deserialize<PrivateLobby>((string)json!);
    }

    /// <inheritdoc />
    public async Task<PrivateLobby?> TakeAsync(string code, CancellationToken cancellationToken)
    {
        var json = await _db.StringGetDeleteAsync(CodeKey(code));
        if (json.IsNull)
            return null;

        var lobby = JsonSerializer.Deserialize<PrivateLobby>((string)json!)!;
        await _db.KeyDeleteAsync(HostKey(lobby.HostId));
        return lobby;
    }

    /// <inheritdoc />
    public async Task<bool> CancelAsync(Guid hostId, CancellationToken cancellationToken)
    {
        var code = await _db.StringGetDeleteAsync(HostKey(hostId));
        if (code.IsNull)
            return false;

        await _db.KeyDeleteAsync(CodeKey((string)code!));
        return true;
    }

    /// <inheritdoc />
    public async Task<bool> HasLobbyAsync(Guid hostId, CancellationToken cancellationToken)
    {
        return await _db.KeyExistsAsync(HostKey(hostId));
    }

    private static string GenerateCode() =>
        string.Create(CodeLength, 0, (span, _) =>
        {
            for (var i = 0; i < span.Length; i++)
                span[i] = CodeAlphabet[RandomNumberGenerator.GetInt32(CodeAlphabet.Length)];
        });

    private static RedisKey CodeKey(string code) => $"lobby:code:{code}";

    private static RedisKey HostKey(Guid hostId) => $"lobby:host:{hostId}";
}
