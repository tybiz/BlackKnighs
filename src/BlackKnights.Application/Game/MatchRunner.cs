using System.Collections.Concurrent;
using BlackKnights.Application.Features.Game.Commands;
using BlackKnights.Application.Interfaces;
using BlackKnights.Application.Models;
using BlackKnights.Core;
using BlackKnights.Domain.Entities;
using BlackKnights.Domain.Exceptions;
using Mediator;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using BlackKnights.Contracts;

namespace BlackKnights.Application.Game;

/// <summary>
/// Hosts all live matches of this instance. <see cref="TickAsync"/> is called by the match loop
/// (every tick); finished matches are saved through <see cref="CompleteMatchCommand"/>.
/// </summary>
public sealed class MatchRunner(
    IMatchNotifier notifier,
    IServiceScopeFactory scopeFactory,
    PlayerPresence presence,
    TimeProvider time,
    IOptions<GameSettings> settings,
    ILogger<MatchRunner> logger)
{
    readonly ConcurrentDictionary<Guid, MatchSession> _sessions = new();
    readonly ConcurrentDictionary<Guid, MatchSession> _sessionsByUser = new();
    readonly object _startGate = new();

    public IReadOnlyCollection<MatchSession> Sessions => _sessions.Values.ToArray();

    public MatchSession? Find(Guid matchId) => _sessions.GetValueOrDefault(matchId);

    public MatchSession? FindByUser(Guid userId) => _sessionsByUser.GetValueOrDefault(userId);

    public bool IsInMatch(Guid userId) => _sessionsByUser.ContainsKey(userId);

    public async Task<MatchSession> StartAsync(MatchMode mode, SessionPlayer player0, SessionPlayer player1, MatchSetup setup)
    {
        var options = settings.Value;
        var session = new MatchSession(Guid.CreateVersion7(), mode, [player0, player1], setup,
            time.GetUtcNow().UtcDateTime.AddSeconds(options.StartDelaySeconds),
            TimeSpan.FromSeconds(options.ReconnectBudgetSeconds));

        lock (_startGate)
        {
            if (IsInMatch(player0.UserId) || IsInMatch(player1.UserId))
                throw new ConflictException("A player is already in a match", ErrorCodes.AlreadyInMatch);
            _sessionsByUser[player0.UserId] = session;
            _sessionsByUser[player1.UserId] = session;
            _sessions[session.Id] = session;
        }

        foreach (var player in session.Players)
            session.SetOnline(player.UserId, presence.IsOnline(player.UserId));

        logger.LogInformation("Match {MatchId} ({Mode}) started: {Player0} vs {Player1}",
            session.Id, mode, player0.Username, player1.Username);
        for (var i = 0; i < 2; i++)
            await SafeNotifyAsync(() => notifier.MatchFound(session.Players[i].UserId, session.MatchFoundFor(i)));
        return session;
    }

    /// <summary>Queues a command of the user for the next tick.</summary>
    public void Submit(Guid userId, Guid matchId, Command command)
    {
        var session = Find(matchId) ?? throw new NotFoundException("Match not found", ErrorCodes.MatchNotFound);
        if (!session.Submit(userId, command))
            throw new ForbiddenException("You don't play in this match", ErrorCodes.NotInMatch);
    }

    public void SetOnline(Guid userId, bool online) => FindByUser(userId)?.SetOnline(userId, online);

    public async Task TickAsync(CancellationToken cancellationToken)
    {
        var now = time.GetUtcNow().UtcDateTime;
        foreach (var session in _sessions.Values)
        {
            SessionUpdate update;
            try
            {
                update = session.Advance(now);
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Match {MatchId} failed to advance", session.Id);
                continue;
            }

            if (update.IsEmpty) continue;
            await DispatchAsync(session, update);
            if (update.JustFinished)
                _ = Task.Run(() => CompleteAsync(session, now), CancellationToken.None);
        }
    }

    async Task DispatchAsync(MatchSession session, SessionUpdate update)
    {
        foreach (var rejection in update.Rejections)
        {
            var userId = session.Players[rejection.Command.Player].UserId;
            await SafeNotifyAsync(() => notifier.CommandRejected(userId, session.Id, rejection.Command.Command, rejection.Rejection!.Value));
        }

        if (update.PlayerViews is { } views)
            for (var i = 0; i < 2; i++)
                await SafeNotifyAsync(() => notifier.PlayerView(session.Players[i].UserId, session.Id, views[i]));
        if (update.ObserverView is { } observerView)
            await SafeNotifyAsync(() => notifier.ObserverView(session.Id, observerView));
        if (update.Events.Count > 0)
            await SafeNotifyAsync(() => notifier.Events(session.Id, session.Players.Select(p => p.UserId).ToArray(), update.Events));
    }

    async Task CompleteAsync(MatchSession session, DateTime endedAtUtc)
    {
        var result = session.Result!;
        MatchCompletion? completion = null;
        try
        {
            await using var scope = scopeFactory.CreateAsyncScope();
            var mediator = scope.ServiceProvider.GetRequiredService<IMediator>();
            completion = await mediator.Send(new CompleteMatchCommand
            {
                MatchId = session.Id,
                Mode = session.Mode,
                PlayerIds = session.Players.Select(p => p.UserId).ToArray(),
                KnightIds = session.Players.Select(p => p.KnightId).ToArray(),
                Result = result,
                Rounds = session.Round,
                StartedAtUtc = session.StartsAtUtc,
                EndedAtUtc = endedAtUtc,
                Log = session.SerializeLog(),
            });
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Saving match {MatchId} failed", session.Id);
        }
        finally
        {
            _sessions.TryRemove(session.Id, out _);
            foreach (var player in session.Players)
                _sessionsByUser.TryRemove(new KeyValuePair<Guid, MatchSession>(player.UserId, session));
        }

        logger.LogInformation("Match {MatchId} ended: winner {Winner}, {Reason}", session.Id, result.Winner, result.Reason);
        for (var i = 0; i < 2; i++)
        {
            var player = completion?.Players[i];
            var dto = new MatchEndedDto(session.Id, result, i, player?.Outcome, player?.RatingBefore, player?.RatingAfter, player?.Rank);
            await SafeNotifyAsync(() => notifier.PlayerMatchEnded(session.Players[i].UserId, dto));
        }
        await SafeNotifyAsync(() => notifier.ObserversMatchEnded(session.Id, new MatchEndedDto(session.Id, result, null, null, null, null, null)));
    }

    async Task SafeNotifyAsync(Func<Task> send)
    {
        try
        {
            await send();
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Sending a match update failed");
        }
    }
}
