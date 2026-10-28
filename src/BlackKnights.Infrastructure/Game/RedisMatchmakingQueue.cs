using System.Text.Json;
using BlackKnights.Application.Interfaces;
using BlackKnights.Domain.Entities;
using StackExchange.Redis;
using BlackKnights.Core;

namespace BlackKnights.Infrastructure.Game;

/// <summary>
/// One sorted set per mode (member = user id, score = rating) plus one entry key per user.
/// The entry key is the source of truth; set members without an entry are stale and get pruned.
/// </summary>
public sealed class RedisMatchmakingQueue(IConnectionMultiplexer redis) : IMatchmakingQueue
{
    // Entries are removed when the user goes offline; the TTL only cleans up after a crash.
    private static readonly TimeSpan EntryLifetime = TimeSpan.FromHours(1);

    private readonly IDatabase _db = redis.GetDatabase();

    /// <inheritdoc />
    public async Task<bool> TryEnqueueAsync(QueueEntry entry, CancellationToken cancellationToken)
    {
        var tx = _db.CreateTransaction();
        tx.AddCondition(Condition.KeyNotExists(EntryKey(entry.UserId)));
        _ = tx.StringSetAsync(EntryKey(entry.UserId), JsonSerializer.Serialize(entry), EntryLifetime);
        _ = tx.SortedSetAddAsync(QueueKey(entry.Mode), entry.UserId.ToString(), entry.Rating);
        return await tx.ExecuteAsync();
    }

    /// <inheritdoc />
    public async Task<bool> RemoveAsync(Guid userId, CancellationToken cancellationToken)
    {
        var json = await _db.StringGetDeleteAsync(EntryKey(userId));
        if (json.IsNull)
            return false;

        var entry = JsonSerializer.Deserialize<QueueEntry>((string)json!)!;
        await _db.SortedSetRemoveAsync(QueueKey(entry.Mode), userId.ToString());
        return true;
    }

    /// <inheritdoc />
    public async Task<bool> ContainsAsync(Guid userId, CancellationToken cancellationToken)
    {
        return await _db.KeyExistsAsync(EntryKey(userId));
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<QueueEntry>> GetAllAsync(MatchMode mode, CancellationToken cancellationToken)
    {
        var members = await _db.SortedSetRangeByRankAsync(QueueKey(mode));
        if (members.Length == 0)
            return [];

        var values = await _db.StringGetAsync(members.Select(m => EntryKey(Guid.Parse((string)m!))).ToArray());
        var entries = new List<QueueEntry>(members.Length);
        for (var i = 0; i < members.Length; i++)
        {
            if (values[i].IsNull)
                await _db.SortedSetRemoveAsync(QueueKey(mode), members[i]);
            else
                entries.Add(JsonSerializer.Deserialize<QueueEntry>((string)values[i]!)!);
        }
        return entries;
    }

    /// <inheritdoc />
    public async Task<bool> TryClaimPairAsync(QueueEntry a, QueueEntry b, CancellationToken cancellationToken)
    {
        var tx = _db.CreateTransaction();
        tx.AddCondition(Condition.KeyExists(EntryKey(a.UserId)));
        tx.AddCondition(Condition.KeyExists(EntryKey(b.UserId)));
        _ = tx.KeyDeleteAsync([EntryKey(a.UserId), EntryKey(b.UserId)]);
        _ = tx.SortedSetRemoveAsync(QueueKey(a.Mode), a.UserId.ToString());
        _ = tx.SortedSetRemoveAsync(QueueKey(b.Mode), b.UserId.ToString());
        return await tx.ExecuteAsync();
    }

    private static RedisKey QueueKey(MatchMode mode) => $"mm:queue:{mode.ToString().ToLowerInvariant()}";

    private static RedisKey EntryKey(Guid userId) => $"mm:entry:{userId}";
}
