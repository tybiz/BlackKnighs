using BlackKnights.Application.Interfaces.Base;
using BlackKnights.Application.Models;
using BlackKnights.Core;
using BlackKnights.Core.Content;
using BlackKnights.Domain.Entities;
using BlackKnights.Contracts;

namespace BlackKnights.Application.Interfaces;

/// <summary>Rules and knight definitions loaded from the content directory.</summary>
public interface IGameContent
{
    Ruleset Rules { get; }
    IReadOnlyList<KnightDefinition> Knights { get; }
    /// <returns>The knight, or null if no knight has this id.</returns>
    KnightDefinition? FindKnight(string id);
}

/// <summary>Repository for player profiles.</summary>
public interface IPlayerProfileRepository : IBaseRepository<PlayerProfile>
{
    /// <summary>Gets the profile of the user, creating it with default rating on first use.</summary>
    Task<PlayerProfile> GetOrCreateAsync(Guid userId, CancellationToken cancellationToken);
}

/// <summary>Repository for finished matches.</summary>
public interface IMatchRecordRepository : IBaseRepository<MatchRecord>
{
    /// <summary>Saves the match and its replay together with all other tracked changes (e.g. profiles).</summary>
    Task CreateWithReplayAsync(MatchRecord match, MatchReplay replay, CancellationToken cancellationToken);
    /// <summary>Gets the user's matches, newest first.</summary>
    Task<IReadOnlyList<MatchHistoryEntry>> GetHistoryAsync(Guid userId, int skip, int take, DateTime nowUtc, CancellationToken cancellationToken);
}

/// <summary>Repository for match replays.</summary>
public interface IMatchReplayRepository
{
    /// <returns>The replay, or null if there is none (any more).</returns>
    Task<MatchReplay?> GetByMatchIdAsync(Guid matchId, CancellationToken cancellationToken);
    /// <returns>Number of deleted replays.</returns>
    Task<int> DeleteExpiredAsync(DateTime nowUtc, CancellationToken cancellationToken);
}

public record QueueEntry(Guid UserId, MatchMode Mode, string KnightId, double Rating, DateTime EnqueuedAtUtc);

/// <summary>Matchmaking queue shared by all API instances.</summary>
public interface IMatchmakingQueue
{
    /// <returns>False if the user is already queued.</returns>
    Task<bool> TryEnqueueAsync(QueueEntry entry, CancellationToken cancellationToken);
    /// <returns>False if the user wasn't queued.</returns>
    Task<bool> RemoveAsync(Guid userId, CancellationToken cancellationToken);
    Task<bool> ContainsAsync(Guid userId, CancellationToken cancellationToken);
    Task<IReadOnlyList<QueueEntry>> GetAllAsync(MatchMode mode, CancellationToken cancellationToken);
    /// <summary>Atomically removes both entries.</summary>
    /// <returns>False (and removes nothing) if either user already left the queue.</returns>
    Task<bool> TryClaimPairAsync(QueueEntry a, QueueEntry b, CancellationToken cancellationToken);
}

public record PrivateLobby(string Code, Guid HostId, string KnightId);

/// <summary>Open private match invites, addressed by a short code.</summary>
public interface IPrivateLobbyStore
{
    /// <returns>The new lobby, or null if the host already has one open.</returns>
    Task<PrivateLobby?> TryCreateAsync(Guid hostId, string knightId, TimeSpan lifetime, CancellationToken cancellationToken);
    Task<PrivateLobby?> FindAsync(string code, CancellationToken cancellationToken);
    /// <summary>Removes the lobby so only one guest can join it.</summary>
    /// <returns>The lobby, or null if it was already taken, cancelled or expired.</returns>
    Task<PrivateLobby?> TakeAsync(string code, CancellationToken cancellationToken);
    Task<bool> CancelAsync(Guid hostId, CancellationToken cancellationToken);
    Task<bool> HasLobbyAsync(Guid hostId, CancellationToken cancellationToken);
}

/// <summary>Pushes match updates to connected clients (SignalR in the API).</summary>
public interface IMatchNotifier
{
    Task MatchFound(Guid userId, MatchFoundDto match);
    Task PlayerView(Guid userId, Guid matchId, MatchView view);
    Task ObserverView(Guid matchId, ObserverView view);
    /// <summary>Public events, to both players and all observers.</summary>
    Task Events(Guid matchId, IReadOnlyList<Guid> playerIds, IReadOnlyList<MatchEvent> events);
    Task CommandRejected(Guid userId, Guid matchId, Command command, RejectionReason reason);
    Task PlayerMatchEnded(Guid userId, MatchEndedDto result);
    Task ObserversMatchEnded(Guid matchId, MatchEndedDto result);
}
