using BlackKnights.Application.Models;
using BlackKnights.Core;
using BlackKnights.Domain.Entities;
using BlackKnights.Domain.Ranking;
using BlackKnights.Contracts;

namespace BlackKnights.Application.Game;

public record SessionPlayer(Guid UserId, string Username, string KnightId, int Rating, RankTier Rank);

/// <summary>What changed during <see cref="MatchSession.Advance"/>; views are null when nothing visible changed.</summary>
public sealed record SessionUpdate(
    IReadOnlyList<MatchView>? PlayerViews,
    ObserverView? ObserverView,
    IReadOnlyList<MatchEvent> Events,
    IReadOnlyList<CommandResult> Rejections,
    bool JustFinished)
{
    public static readonly SessionUpdate None = new(null, null, [], [], false);

    public bool IsEmpty => PlayerViews is null && Events.Count == 0 && Rejections.Count == 0 && !JustFinished;
}

/// <summary>
/// One live match: the Core simulation plus connection state. Commands are stamped with the first
/// tick not yet simulated when <see cref="Advance"/> runs, so the server alone decides timing.
/// Thread-safe: commands arrive from hub calls while the match loop advances it.
/// </summary>
public sealed class MatchSession
{
    readonly object _gate = new();
    readonly Match _match;
    readonly List<PlayerCommand> _pending = [];
    readonly bool[] _online = [true, true];
    readonly int[] _reconnectTicksLeft = new int[2];
    readonly long _tickLength;
    bool _started;
    bool _finishReported;

    public MatchSession(Guid id, MatchMode mode, IReadOnlyList<SessionPlayer> players, MatchSetup setup,
        DateTime startsAtUtc, TimeSpan reconnectBudget)
    {
        if (players.Count != 2) throw new ArgumentException("A match needs exactly two players.", nameof(players));
        Id = id;
        Mode = mode;
        Players = players;
        StartsAtUtc = startsAtUtc;
        _match = Match.Create(setup);
        _tickLength = TimeSpan.TicksPerSecond / setup.Rules.TickRate;
        var budgetTicks = (int)Math.Ceiling(reconnectBudget.TotalSeconds * setup.Rules.TickRate);
        _reconnectTicksLeft[0] = _reconnectTicksLeft[1] = Math.Max(1, budgetTicks);
    }

    public Guid Id { get; }
    public MatchMode Mode { get; }
    public IReadOnlyList<SessionPlayer> Players { get; }
    public DateTime StartsAtUtc { get; }
    public int TickRate => _match.State.Rules.TickRate;

    public bool IsFinished { get { lock (_gate) return _match.IsFinished; } }
    public int Round { get { lock (_gate) return _match.State.Round; } }
    public MatchResult? Result { get { lock (_gate) return _match.State.Result; } }

    public int? IndexOf(Guid userId) =>
        Players[0].UserId == userId ? 0 : Players[1].UserId == userId ? 1 : null;

    /// <returns>False if the user doesn't play in this match.</returns>
    public bool Submit(Guid userId, Command command)
    {
        if (IndexOf(userId) is not { } index) return false;
        lock (_gate)
        {
            if (!_match.IsFinished) _pending.Add(new PlayerCommand(index, command));
        }
        return true;
    }

    public void SetOnline(Guid userId, bool online)
    {
        if (IndexOf(userId) is not { } index) return;
        lock (_gate) _online[index] = online;
    }

    public bool IsOnline(int index) { lock (_gate) return _online[index]; }

    /// <summary>Remaining reconnect time of the player, in ticks.</summary>
    public int ReconnectTicksLeft(int index) { lock (_gate) return _reconnectTicksLeft[index]; }

    /// <summary>Simulates every tick due by <paramref name="nowUtc"/>; tick 0 runs at <see cref="StartsAtUtc"/>.</summary>
    public SessionUpdate Advance(DateTime nowUtc)
    {
        lock (_gate)
        {
            if (nowUtc < StartsAtUtc || _finishReported) return SessionUpdate.None;

            var dueTicks = (nowUtc - StartsAtUtc).Ticks / _tickLength + 1;
            var changed = !_started;
            _started = true;
            var events = new List<MatchEvent>();
            var rejections = new List<CommandResult>();

            while (!_match.IsFinished && _match.State.Tick < dueTicks)
            {
                var batch = new List<PlayerCommand>(_pending);
                _pending.Clear();
                for (var i = 0; i < 2; i++)
                {
                    // Running out of reconnect time is a logged forfeit, so replays end the same way.
                    if (!_online[i] && _reconnectTicksLeft[i] > 0 && --_reconnectTicksLeft[i] == 0)
                        batch.Add(new PlayerCommand(i, new ForfeitCommand()));
                }

                var step = _match.Step(batch);
                events.AddRange(step.Events);
                foreach (var result in step.Commands)
                {
                    if (result.Accepted) changed = true;
                    else rejections.Add(result);
                }
                if (step.Events.Count > 0) changed = true;
            }

            var justFinished = _match.IsFinished;
            _finishReported = justFinished;
            if (!changed && rejections.Count == 0 && !justFinished) return SessionUpdate.None;

            return new SessionUpdate(
                changed ? [_match.ViewFor(0), _match.ViewFor(1)] : null,
                changed ? _match.ViewForObserver() : null,
                events,
                rejections,
                justFinished);
        }
    }

    public MatchView ViewFor(int index) { lock (_gate) return _match.ViewFor(index); }

    public ObserverView ViewForObserver() { lock (_gate) return _match.ViewForObserver(); }

    /// <summary>Serialized match log (replay JSON).</summary>
    public byte[] SerializeLog() { lock (_gate) return MatchLogSerializer.SerializeToUtf8Bytes(_match.Log); }

    public MatchFoundDto MatchFoundFor(int index) =>
        new(Id, Mode, index, PlayerDtos(), StartsAtUtc, TickRate);

    public IReadOnlyList<MatchPlayerDto> PlayerDtos() =>
        Players.Select((p, i) => new MatchPlayerDto(i, p.UserId, p.Username, p.KnightId, p.Rating, p.Rank)).ToArray();
}
