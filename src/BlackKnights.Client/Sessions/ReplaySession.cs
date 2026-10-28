using BlackKnights.Core;

namespace BlackKnights.Client.Sessions;

/// <summary>
/// Plays back a match log by re-running the deterministic simulation. Supports pause, speed, seeking
/// and switching whose eyes the view shows. Read-only: <see cref="Send"/> throws.
/// </summary>
public sealed class ReplaySession : GameSessionBase
{
    readonly MatchLog _log;
    Match _match;
    int _nextCommand;
    TimeSpan _clock;
    double _speed = 1;

    /// <param name="playerNames">Names for the two players; defaults to the knights' names.</param>
    /// <param name="perspective">Player whose view is shown.</param>
    public ReplaySession(MatchLog log, IReadOnlyList<string>? playerNames = null, int perspective = 0)
    {
        if (perspective is not (0 or 1)) throw new ArgumentOutOfRangeException(nameof(perspective));
        _log = log;
        _match = Match.Create(log.Setup);
        YourIndex = perspective;
        Players = log.Setup.Knights
            .Select((knight, i) => new SessionPlayer(i, playerNames?.ElementAtOrDefault(i) ?? knight.Name, knight.Id))
            .ToArray();
    }

    /// <summary>A replay downloaded from the server or saved locally (Core's replay JSON).</summary>
    public static ReplaySession FromJson(byte[] json, IReadOnlyList<string>? playerNames = null, int perspective = 0) =>
        new(MatchLogSerializer.Deserialize(json), playerNames, perspective);

    public override SessionKind Kind => SessionKind.Replay;
    public override bool CanSendCommands => false;

    public int Tick => _match.State.Tick;
    public int EndTick => _log.EndTick;
    public int TickRate => _log.Setup.Rules.TickRate;

    public bool IsPlaying { get; set; } = true;

    /// <summary>Playback speed, e.g. 0.5, 1, 2, 4.</summary>
    public double Speed
    {
        get => _speed;
        set => _speed = value > 0 ? value : throw new ArgumentOutOfRangeException(nameof(value), "Speed must be positive.");
    }

    /// <summary>Switches whose view is shown; raises <see cref="IGameSession.ViewChanged"/>.</summary>
    public int Perspective
    {
        get => YourIndex;
        set
        {
            if (value is not (0 or 1)) throw new ArgumentOutOfRangeException(nameof(value));
            YourIndex = value;
            PublishView(_match.ViewFor(value));
        }
    }

    protected override double ClockRate => IsPlaying && !IsFinished ? Speed : 0;

    public override void Send(Command command) =>
        throw new InvalidOperationException("Replays are read-only.");

    /// <summary>Jumps to a tick (clamped to the replay). Events between are skipped; only the view updates.</summary>
    public void Seek(int tick)
    {
        tick = Math.Clamp(tick, 0, EndTick);
        if (tick < Tick)
        {
            _match = Match.Create(_log.Setup);
            _nextCommand = 0;
            ClearResult();
        }
        StepTo(tick, publishEvents: false);
        _clock = TimeSpan.FromSeconds((double)Tick / TickRate);
        PublishView(_match.ViewFor(YourIndex));
    }

    protected override void OnUpdate(TimeSpan delta)
    {
        if (View is null)
        {
            PublishView(_match.ViewFor(YourIndex));
            return;
        }
        if (!IsPlaying || IsFinished) return;

        _clock += TimeSpan.FromTicks((long)(delta.Ticks * Speed));
        var target = (int)Math.Min(EndTick, _clock.TotalSeconds * TickRate + 1);
        StepTo(target, publishEvents: true);
    }

    void StepTo(int targetTick, bool publishEvents)
    {
        var events = new List<MatchEvent>();
        var changed = false;
        var commands = _log.Commands;
        var batch = new List<PlayerCommand>();

        while (Tick < targetTick)
        {
            batch.Clear();
            while (_nextCommand < commands.Count && commands[_nextCommand].Tick == Tick)
                batch.Add(commands[_nextCommand++].Command);

            var step = _match.Step(batch);
            events.AddRange(step.Events);
            changed |= step.Events.Count > 0 || step.Commands.Any(c => c.Accepted);
        }

        if (!publishEvents) return;
        if (changed) PublishView(_match.ViewFor(YourIndex));
        PublishEvents(events);
        if (Tick >= EndTick && _match.State.Result is { } result)
            PublishEnded(new SessionResult(result, OutcomeFor(result, YourIndex)));
    }
}
