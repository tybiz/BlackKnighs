using BlackKnights.Core;

namespace BlackKnights.Contracts;

/// <summary>
/// Methods clients call on the game hub (<see cref="Path"/>). The server's hub implements this interface,
/// so a renamed or changed method breaks the build instead of failing at runtime; clients invoke
/// methods by <c>nameof(IGameHub.X)</c>.
/// </summary>
public interface IGameHub
{
    const string Path = "/hubs/game";

    /// <summary>Joins the ranked or casual queue; <see cref="IGameClient.MatchFound"/> follows when paired.</summary>
    Task JoinQueue(MatchMode mode, string knightId);

    Task LeaveQueue();

    /// <summary>Opens a private match; returns the invite code.</summary>
    Task<string> CreatePrivateMatch(string knightId);

    /// <summary>Joins a private match by code; returns the match id.</summary>
    Task<Guid> JoinPrivateMatch(string code, string knightId);

    Task CancelPrivateMatch();

    /// <summary>Queues a command for the next tick.</summary>
    void SendCommand(Guid matchId, Command command);

    void Forfeit(Guid matchId);

    /// <summary>Starts receiving a live match's public updates; returns its current view.</summary>
    Task<ObserverView> Observe(Guid matchId);

    Task StopObserving(Guid matchId);
}

/// <summary>Methods the server calls on game clients.</summary>
public interface IGameClient
{
    /// <summary>A match was created for you, or you reconnected to a running one.</summary>
    Task MatchFound(MatchFoundDto match);

    /// <summary>Your filtered view; sent whenever something visible to you changed.</summary>
    Task MatchView(MatchViewMessage message);

    /// <summary>Public view of a match you observe.</summary>
    Task ObserverView(ObserverViewMessage message);

    /// <summary>Public events (round started/resolved, pass, match ended) for players and observers.</summary>
    Task MatchEvents(MatchEventsMessage message);

    /// <summary>One of your commands was rejected by the simulation.</summary>
    Task CommandRejected(CommandRejectedMessage message);

    /// <summary>The match ended; players get their rating change.</summary>
    Task MatchEnded(MatchEndedDto result);
}

// Each server → client message is one object, so Core's polymorphic types (Command, MatchEvent)
// keep their "type" discriminator in JSON.

public record MatchViewMessage(Guid MatchId, MatchView View);

public record ObserverViewMessage(Guid MatchId, ObserverView View);

public record MatchEventsMessage(Guid MatchId, IReadOnlyList<MatchEvent> Events);

public record CommandRejectedMessage(Guid MatchId, Command Command, RejectionReason Reason);

/// <summary>Hub errors arrive as <c>"{code}: {message}"</c>; codes are listed in docs/server.md.</summary>
public static class HubErrors
{
    public static (string? Code, string Message) Parse(string hubMessage)
    {
        // The .NET client prefixes the server's text with "An unexpected error occurred invoking 'X' on the server. HubException: ".
        var text = hubMessage;
        var marker = text.LastIndexOf("HubException: ", StringComparison.Ordinal);
        if (marker >= 0) text = text[(marker + "HubException: ".Length)..];

        var colon = text.IndexOf(": ", StringComparison.Ordinal);
        if (colon > 0 && text[..colon].All(c => c is '_' or (>= 'a' and <= 'z')))
            return (text[..colon], text[(colon + 2)..]);
        return (null, text);
    }
}
