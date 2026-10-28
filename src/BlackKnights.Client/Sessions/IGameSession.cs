using BlackKnights.Core;

namespace BlackKnights.Client.Sessions;

public enum SessionKind { Local, Online, Replay }

/// <summary>A participant as shown in the UI. Rating and rank are only known online.</summary>
public record SessionPlayer(int Index, string Name, string KnightId, int? Rating = null, RankTier? Rank = null);

/// <summary>How the match ended, from the viewer's side. Rating fields are only set for ranked matches.</summary>
public record SessionResult(MatchResult Result, MatchOutcome? Outcome, int? RatingBefore = null, int? RatingAfter = null, RankTier? Rank = null);

/// <summary>
/// The boundary between game logic and presentation: one match, whether it runs locally against a bot,
/// online on the server, or is a replay. The presentation only sends commands and renders what it gets;
/// it never computes game state itself.
/// </summary>
/// <remarks>
/// Call <see cref="Update"/> once per frame from the presentation's main thread. Every event is raised
/// inside <see cref="Update"/>, on that thread, in the order things happened (rejections, view, events,
/// end), so UI code never deals with background threads.
/// </remarks>
public interface IGameSession : IDisposable
{
    SessionKind Kind { get; }
    IReadOnlyList<SessionPlayer> Players { get; }

    /// <summary>Whose eyes <see cref="View"/> shows (the player; switchable in replays).</summary>
    int YourIndex { get; }

    /// <summary>Latest view; null until the first <see cref="Update"/> (or until an online match starts).</summary>
    MatchView? View { get; }

    SessionResult? Result { get; }
    bool IsFinished { get; }

    /// <summary>False for replays and finished matches.</summary>
    bool CanSendCommands { get; }

    event Action<MatchView>? ViewChanged;
    event Action<IReadOnlyList<MatchEvent>>? EventsReceived;
    event Action<Command, RejectionReason>? CommandRejected;
    event Action<SessionResult>? Ended;

    /// <summary>Sends a player command; it takes effect on the next simulated tick.</summary>
    void Send(Command command);

    /// <summary>Advances the session by the frame time and raises pending events.</summary>
    void Update(TimeSpan delta);

    /// <summary>
    /// Seconds until a tick of the current view (round end, cooldowns), counted down smoothly between
    /// views; never negative. Stops while a local match or replay is paused.
    /// </summary>
    double SecondsUntil(int tick);
}
