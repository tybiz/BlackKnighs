using BlackKnights.Application.Interfaces;
using BlackKnights.Application.Models;
using BlackKnights.Core;
using Microsoft.AspNetCore.SignalR;
using BlackKnights.Contracts;

namespace BlackKnights.Api.Hubs;

public sealed class SignalRMatchNotifier(IHubContext<GameHub, IGameClient> hub) : IMatchNotifier
{
    public Task MatchFound(Guid userId, MatchFoundDto match) =>
        hub.Clients.User(userId.ToString()).MatchFound(match);

    public Task PlayerView(Guid userId, Guid matchId, MatchView view) =>
        hub.Clients.User(userId.ToString()).MatchView(new MatchViewMessage(matchId, view));

    public Task ObserverView(Guid matchId, ObserverView view) =>
        hub.Clients.Group(GameHub.ObserverGroup(matchId)).ObserverView(new ObserverViewMessage(matchId, view));

    public Task Events(Guid matchId, IReadOnlyList<Guid> playerIds, IReadOnlyList<MatchEvent> events)
    {
        var message = new MatchEventsMessage(matchId, events);
        return Task.WhenAll(
            hub.Clients.Users(playerIds.Select(id => id.ToString()).ToArray()).MatchEvents(message),
            hub.Clients.Group(GameHub.ObserverGroup(matchId)).MatchEvents(message));
    }

    public Task CommandRejected(Guid userId, Guid matchId, Command command, RejectionReason reason) =>
        hub.Clients.User(userId.ToString()).CommandRejected(new CommandRejectedMessage(matchId, command, reason));

    public Task PlayerMatchEnded(Guid userId, MatchEndedDto result) =>
        hub.Clients.User(userId.ToString()).MatchEnded(result);

    public Task ObserversMatchEnded(Guid matchId, MatchEndedDto result) =>
        hub.Clients.Group(GameHub.ObserverGroup(matchId)).MatchEnded(result);
}
