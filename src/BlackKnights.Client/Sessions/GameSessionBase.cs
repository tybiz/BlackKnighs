using BlackKnights.Core;

namespace BlackKnights.Client.Sessions;

/// <summary>Event plumbing and the view clock shared by all session kinds.</summary>
public abstract class GameSessionBase : IGameSession
{
    TimeSpan _sinceView;

    /// <summary>Sessions are created by this library only (local, online, replay).</summary>
    private protected GameSessionBase() { }

    public abstract SessionKind Kind { get; }
    public IReadOnlyList<SessionPlayer> Players { get; protected init; } = [];
    public int YourIndex { get; protected set; }
    public MatchView? View { get; private set; }
    public SessionResult? Result { get; private set; }
    public bool IsFinished => Result is not null;
    public virtual bool CanSendCommands => !IsFinished;

    public event Action<MatchView>? ViewChanged;
    public event Action<IReadOnlyList<MatchEvent>>? EventsReceived;
    public event Action<Command, RejectionReason>? CommandRejected;
    public event Action<SessionResult>? Ended;

    public abstract void Send(Command command);

    public void Update(TimeSpan delta)
    {
        _sinceView += TimeSpan.FromTicks((long)(delta.Ticks * ClockRate));
        OnUpdate(delta);
    }

    public double SecondsUntil(int tick)
    {
        if (View is not { } view) return 0;
        var now = view.Tick + _sinceView.TotalSeconds * view.TickRate;
        return Math.Max(0, (tick - now) / view.TickRate);
    }

    public virtual void Dispose()
    {
    }

    protected abstract void OnUpdate(TimeSpan delta);

    /// <summary>How fast match time passes relative to real time: 0 while paused, the speed in replays.</summary>
    protected virtual double ClockRate => 1;

    protected void PublishRejected(Command command, RejectionReason reason) => CommandRejected?.Invoke(command, reason);

    protected void PublishView(MatchView view)
    {
        View = view;
        _sinceView = TimeSpan.Zero;
        ViewChanged?.Invoke(view);
    }

    protected void PublishEvents(IReadOnlyList<MatchEvent> events)
    {
        if (events.Count > 0) EventsReceived?.Invoke(events);
    }

    protected void PublishEnded(SessionResult result)
    {
        if (Result is not null) return;
        Result = result;
        Ended?.Invoke(result);
    }

    /// <summary>For replays seeking back before the end.</summary>
    protected void ClearResult() => Result = null;

    protected static MatchOutcome OutcomeFor(MatchResult result, int playerIndex) =>
        result.Winner is null ? MatchOutcome.Draw : result.Winner == playerIndex ? MatchOutcome.Win : MatchOutcome.Loss;
}
