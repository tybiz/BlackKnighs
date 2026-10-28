using System.Collections.Concurrent;
using BlackKnights.Application.Interfaces;
using BlackKnights.Application.Models;
using BlackKnights.Core;
using BlackKnights.Core.Content;
using BlackKnights.Domain.Entities;
using BlackKnights.Contracts;

namespace BlackKnights.Server.Tests;

internal sealed class TestContent : IGameContent
{
    static readonly string Root = Path.Combine(AppContext.BaseDirectory, "content");

    public static readonly TestContent Instance = new();

    TestContent()
    {
        Rules = ContentLoader.LoadRuleset(Path.Combine(Root, "rules", "default.json"));
        Knights = ContentLoader.LoadKnights(Path.Combine(Root, "knights"));
    }

    public Ruleset Rules { get; }
    public IReadOnlyList<KnightDefinition> Knights { get; }
    public KnightDefinition? FindKnight(string id) => Knights.FirstOrDefault(k => k.Id == id);
}

internal sealed class FakeNotifier : IMatchNotifier
{
    public ConcurrentQueue<(Guid UserId, MatchFoundDto Match)> Found { get; } = new();
    public ConcurrentQueue<(Guid UserId, MatchView View)> Views { get; } = new();
    public ConcurrentQueue<ObserverView> ObserverViews { get; } = new();
    public ConcurrentQueue<MatchEvent> PublishedEvents { get; } = new();
    public ConcurrentQueue<(Guid UserId, RejectionReason Reason)> Rejections { get; } = new();
    public ConcurrentQueue<(Guid UserId, MatchEndedDto Result)> Ended { get; } = new();
    public TaskCompletionSource ObserversEnded { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

    public Task MatchFound(Guid userId, MatchFoundDto match) { Found.Enqueue((userId, match)); return Task.CompletedTask; }
    public Task PlayerView(Guid userId, Guid matchId, MatchView view) { Views.Enqueue((userId, view)); return Task.CompletedTask; }
    public Task ObserverView(Guid matchId, ObserverView view) { ObserverViews.Enqueue(view); return Task.CompletedTask; }

    public Task Events(Guid matchId, IReadOnlyList<Guid> playerIds, IReadOnlyList<MatchEvent> events)
    {
        foreach (var e in events) PublishedEvents.Enqueue(e);
        return Task.CompletedTask;
    }

    public Task CommandRejected(Guid userId, Guid matchId, Command command, RejectionReason reason)
    {
        Rejections.Enqueue((userId, reason));
        return Task.CompletedTask;
    }

    public Task PlayerMatchEnded(Guid userId, MatchEndedDto result) { Ended.Enqueue((userId, result)); return Task.CompletedTask; }
    public Task ObserversMatchEnded(Guid matchId, MatchEndedDto result) { ObserversEnded.TrySetResult(); return Task.CompletedTask; }
}

internal sealed class FakeUsers : IUserRepository
{
    public ConcurrentDictionary<Guid, User> Users { get; } = new();

    public User Add(string username)
    {
        var user = new User { Username = username, Email = $"{username}@test.local", HashedPassword = "x", IsEmailConfirmed = true };
        Users[user.Id] = user;
        return user;
    }

    public Task<User?> GetByIdAsync(Guid id, CancellationToken cancellationToken) => Task.FromResult(Users.GetValueOrDefault(id));
    public Task<User?> GetByUsernameAsync(string username, CancellationToken cancellationToken) =>
        Task.FromResult(Users.Values.FirstOrDefault(u => u.Username == username));
    public Task<User?> GetByEmailAsync(string email, CancellationToken cancellationToken) => throw new NotSupportedException();
    public Task<bool> ExistsByEmailAsync(string email, CancellationToken cancellationToken) => throw new NotSupportedException();
    public Task<bool> ExistsByUsernameAsync(string username, CancellationToken cancellationToken) => throw new NotSupportedException();
    public Task<User> ConfirmEmailAsync(Guid userId, CancellationToken cancellationToken) => throw new NotSupportedException();
    public Task<User> RequestEmailChangeAsync(Guid userId, string newEmail, CancellationToken cancellationToken) => throw new NotSupportedException();
    public Task<User> ConfirmEmailChangeAsync(Guid userId, CancellationToken cancellationToken) => throw new NotSupportedException();
    public Task<User> CreateAsync(User entity, CancellationToken cancellationToken) => throw new NotSupportedException();
    public Task<User> UpdateAsync(User entity, CancellationToken cancellationToken) => throw new NotSupportedException();
    public Task DeleteAsync(Guid id, CancellationToken cancellationToken) => throw new NotSupportedException();
}

internal sealed class FakeProfiles : IPlayerProfileRepository
{
    public ConcurrentDictionary<Guid, PlayerProfile> Profiles { get; } = new();

    public Task<PlayerProfile> GetOrCreateAsync(Guid userId, CancellationToken cancellationToken) =>
        Task.FromResult(Profiles.GetOrAdd(userId, id => new PlayerProfile { UserId = id }));

    public Task<PlayerProfile?> GetByIdAsync(Guid id, CancellationToken cancellationToken) => throw new NotSupportedException();
    public Task<PlayerProfile> CreateAsync(PlayerProfile entity, CancellationToken cancellationToken) => throw new NotSupportedException();
    public Task<PlayerProfile> UpdateAsync(PlayerProfile entity, CancellationToken cancellationToken) => throw new NotSupportedException();
    public Task DeleteAsync(Guid id, CancellationToken cancellationToken) => throw new NotSupportedException();
}

internal sealed class FakeMatches : IMatchRecordRepository, IMatchReplayRepository
{
    public ConcurrentDictionary<Guid, MatchRecord> Records { get; } = new();
    public ConcurrentDictionary<Guid, MatchReplay> Replays { get; } = new();

    public Task CreateWithReplayAsync(MatchRecord match, MatchReplay replay, CancellationToken cancellationToken)
    {
        Records[match.Id] = match;
        Replays[match.Id] = replay;
        return Task.CompletedTask;
    }

    public Task<MatchRecord?> GetByIdAsync(Guid id, CancellationToken cancellationToken) => Task.FromResult(Records.GetValueOrDefault(id));
    public Task<MatchReplay?> GetByMatchIdAsync(Guid matchId, CancellationToken cancellationToken) => Task.FromResult(Replays.GetValueOrDefault(matchId));

    public Task<int> DeleteExpiredAsync(DateTime nowUtc, CancellationToken cancellationToken)
    {
        var expired = Replays.Where(r => r.Value.ExpiresAtUtc <= nowUtc).Select(r => r.Key).ToArray();
        foreach (var id in expired) Replays.TryRemove(id, out _);
        return Task.FromResult(expired.Length);
    }

    public Task<IReadOnlyList<MatchHistoryEntry>> GetHistoryAsync(Guid userId, int skip, int take, DateTime nowUtc, CancellationToken cancellationToken) => throw new NotSupportedException();
    public Task<MatchRecord> CreateAsync(MatchRecord entity, CancellationToken cancellationToken) => throw new NotSupportedException();
    public Task<MatchRecord> UpdateAsync(MatchRecord entity, CancellationToken cancellationToken) => throw new NotSupportedException();
    public Task DeleteAsync(Guid id, CancellationToken cancellationToken) => throw new NotSupportedException();
}

internal sealed class FakeQueue : IMatchmakingQueue
{
    public ConcurrentDictionary<Guid, QueueEntry> Entries { get; } = new();

    public Task<bool> TryEnqueueAsync(QueueEntry entry, CancellationToken cancellationToken) => Task.FromResult(Entries.TryAdd(entry.UserId, entry));
    public Task<bool> RemoveAsync(Guid userId, CancellationToken cancellationToken) => Task.FromResult(Entries.TryRemove(userId, out _));
    public Task<bool> ContainsAsync(Guid userId, CancellationToken cancellationToken) => Task.FromResult(Entries.ContainsKey(userId));
    public Task<IReadOnlyList<QueueEntry>> GetAllAsync(MatchMode mode, CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<QueueEntry>>(Entries.Values.Where(e => e.Mode == mode).ToArray());

    public Task<bool> TryClaimPairAsync(QueueEntry a, QueueEntry b, CancellationToken cancellationToken)
    {
        lock (Entries)
        {
            if (!Entries.ContainsKey(a.UserId) || !Entries.ContainsKey(b.UserId)) return Task.FromResult(false);
            Entries.TryRemove(a.UserId, out _);
            Entries.TryRemove(b.UserId, out _);
            return Task.FromResult(true);
        }
    }
}

internal sealed class FakeLobbies : IPrivateLobbyStore
{
    public ConcurrentDictionary<string, PrivateLobby> Lobbies { get; } = new();
    int _next;

    public Task<PrivateLobby?> TryCreateAsync(Guid hostId, string knightId, TimeSpan lifetime, CancellationToken cancellationToken)
    {
        if (Lobbies.Values.Any(l => l.HostId == hostId)) return Task.FromResult<PrivateLobby?>(null);
        var lobby = new PrivateLobby($"CODE{Interlocked.Increment(ref _next)}", hostId, knightId);
        Lobbies[lobby.Code] = lobby;
        return Task.FromResult<PrivateLobby?>(lobby);
    }

    public Task<PrivateLobby?> FindAsync(string code, CancellationToken cancellationToken) => Task.FromResult(Lobbies.GetValueOrDefault(code));
    public Task<PrivateLobby?> TakeAsync(string code, CancellationToken cancellationToken) =>
        Task.FromResult(Lobbies.TryRemove(code, out var lobby) ? lobby : null);

    public Task<bool> CancelAsync(Guid hostId, CancellationToken cancellationToken)
    {
        var lobby = Lobbies.Values.FirstOrDefault(l => l.HostId == hostId);
        return Task.FromResult(lobby is not null && Lobbies.TryRemove(lobby.Code, out _));
    }

    public Task<bool> HasLobbyAsync(Guid hostId, CancellationToken cancellationToken) =>
        Task.FromResult(Lobbies.Values.Any(l => l.HostId == hostId));
}
