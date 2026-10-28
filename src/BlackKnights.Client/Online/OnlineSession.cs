using System.Collections.Concurrent;
using BlackKnights.Client.Sessions;
using BlackKnights.Contracts;
using BlackKnights.Core;

namespace BlackKnights.Client.Online;

/// <summary>
/// A match running on the server. Created by <see cref="GameConnection"/> when a match is found; messages
/// arrive on background threads and are queued until <see cref="IGameSession.Update"/> raises them.
/// </summary>
public sealed class OnlineSession : GameSessionBase
{
    readonly GameConnection _connection;
    readonly ConcurrentQueue<Action> _inbox = new();

    internal OnlineSession(GameConnection connection, MatchFoundDto match)
    {
        _connection = connection;
        MatchId = match.MatchId;
        Mode = match.Mode;
        StartsAtUtc = match.StartsAtUtc;
        YourIndex = match.YourIndex;
        Players = match.Players.Select(p => new SessionPlayer(p.Index, p.Username, p.KnightId, p.Rating, p.Rank)).ToArray();
    }

    public override SessionKind Kind => SessionKind.Online;
    public Guid MatchId { get; }
    public MatchMode Mode { get; }

    /// <summary>When tick 0 runs (a few seconds after the match was found).</summary>
    public DateTime StartsAtUtc { get; }

    public override void Send(Command command)
    {
        if (!IsFinished) _connection.SendCommand(MatchId, command);
    }

    public void Forfeit() => Send(new ForfeitCommand());

    protected override void OnUpdate(TimeSpan delta)
    {
        while (_inbox.TryDequeue(out var action))
            action();
    }

    // Called by GameConnection on SignalR threads; raised later in Update.
    internal void ReceiveView(MatchView view) => _inbox.Enqueue(() => PublishView(view));
    internal void ReceiveEvents(IReadOnlyList<MatchEvent> events) => _inbox.Enqueue(() => PublishEvents(events));
    internal void ReceiveRejection(Command command, RejectionReason reason) => _inbox.Enqueue(() => PublishRejected(command, reason));

    internal void ReceiveEnd(MatchEndedDto ended) => _inbox.Enqueue(() =>
        PublishEnded(new SessionResult(ended.Result, ended.Outcome, ended.RatingBefore, ended.RatingAfter, ended.Rank)));
}

/// <summary>A live match watched as an observer: public information of both players only.</summary>
public sealed class ObserverSession : IDisposable
{
    readonly GameConnection _connection;
    readonly ConcurrentQueue<Action> _inbox = new();
    bool _disposed;

    internal ObserverSession(GameConnection connection, Guid matchId, ObserverView view)
    {
        _connection = connection;
        MatchId = matchId;
        View = view;
    }

    public Guid MatchId { get; }
    public ObserverView View { get; private set; }
    public MatchResult? Result { get; private set; }

    public event Action<ObserverView>? ViewChanged;
    public event Action<IReadOnlyList<MatchEvent>>? EventsReceived;
    public event Action<MatchResult>? Ended;

    /// <summary>Raises pending events; call once per frame from the main thread.</summary>
    public void Update()
    {
        while (_inbox.TryDequeue(out var action))
            action();
    }

    /// <summary>Stops observing.</summary>
    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        _connection.StopObserving(MatchId);
    }

    internal void ReceiveView(ObserverView view) => _inbox.Enqueue(() =>
    {
        View = view;
        ViewChanged?.Invoke(view);
    });

    internal void ReceiveEvents(IReadOnlyList<MatchEvent> events) => _inbox.Enqueue(() => EventsReceived?.Invoke(events));

    internal void ReceiveEnd(MatchResult result) => _inbox.Enqueue(() =>
    {
        Result = result;
        Ended?.Invoke(result);
    });
}
