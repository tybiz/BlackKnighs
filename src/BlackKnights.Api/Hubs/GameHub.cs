using BlackKnights.Api.Extensions;
using BlackKnights.Application.Features.Game.Commands;
using BlackKnights.Application.Game;
using BlackKnights.Core;
using BlackKnights.Domain.Entities;
using BlackKnights.Domain.Exceptions;
using Mediator;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;
using BlackKnights.Contracts;

namespace BlackKnights.Api.Hubs;

/// <summary>
/// Real-time game connection: queue, private matches, match commands and observing.
/// Connect with the access token as <c>?access_token=...</c>.
/// </summary>
[Authorize]
public sealed class GameHub(IMediator mediator, MatchRunner runner, PlayerPresence presence) : Hub<IGameClient>, IGameHub
{
    public const string Path = IGameHub.Path;

    public static string ObserverGroup(Guid matchId) => $"observers:{matchId}";

    private Guid UserId => Context.User!.GetUserId();

    public override async Task OnConnectedAsync()
    {
        var userId = UserId;
        if (presence.Connected(userId))
        {
            // Queue entries and lobbies only exist for online users; drop leftovers (e.g. after a restart).
            await mediator.Send(new LeaveQueueCommand { UserId = userId });
            await mediator.Send(new CancelPrivateLobbyCommand { UserId = userId });
            runner.SetOnline(userId, true);
        }

        if (runner.FindByUser(userId) is { IsFinished: false } session)
        {
            var index = session.IndexOf(userId)!.Value;
            await Clients.Caller.MatchFound(session.MatchFoundFor(index));
            await Clients.Caller.MatchView(new MatchViewMessage(session.Id, session.ViewFor(index)));
        }

        await base.OnConnectedAsync();
    }

    public override async Task OnDisconnectedAsync(Exception? exception)
    {
        var userId = UserId;
        if (presence.Disconnected(userId))
        {
            runner.SetOnline(userId, false);
            await mediator.Send(new LeaveQueueCommand { UserId = userId });
            await mediator.Send(new CancelPrivateLobbyCommand { UserId = userId });
        }

        await base.OnDisconnectedAsync(exception);
    }

    /// <summary>Joins the ranked or casual queue; <c>MatchFound</c> follows when an opponent is found.</summary>
    public async Task JoinQueue(MatchMode mode, string knightId) =>
        await mediator.Send(new JoinQueueCommand { UserId = UserId, Mode = mode, KnightId = knightId });

    public async Task LeaveQueue() =>
        await mediator.Send(new LeaveQueueCommand { UserId = UserId });

    /// <summary>Opens a private match; returns the invite code for the opponent.</summary>
    public async Task<string> CreatePrivateMatch(string knightId) =>
        (await mediator.Send(new CreatePrivateLobbyCommand { UserId = UserId, KnightId = knightId })).Code;

    /// <summary>Joins a private match by code; returns the match id. Both players get <c>MatchFound</c>.</summary>
    public async Task<Guid> JoinPrivateMatch(string code, string knightId) =>
        await mediator.Send(new JoinPrivateLobbyCommand { UserId = UserId, Code = code, KnightId = knightId });

    public async Task CancelPrivateMatch() =>
        await mediator.Send(new CancelPrivateLobbyCommand { UserId = UserId });

    /// <summary>Queues a command for the next tick, e.g. <c>{"type":"play","card":12}</c>.</summary>
    public void SendCommand(Guid matchId, Command command) =>
        runner.Submit(UserId, matchId, command);

    public void Forfeit(Guid matchId) =>
        runner.Submit(UserId, matchId, new ForfeitCommand());

    /// <summary>Starts receiving <c>ObserverView</c> and events of a live match; returns its current view.</summary>
    public async Task<ObserverView> Observe(Guid matchId)
    {
        var session = runner.Find(matchId) ?? throw new NotFoundException("Match not found", ErrorCodes.MatchNotFound);
        await Groups.AddToGroupAsync(Context.ConnectionId, ObserverGroup(matchId));
        return session.ViewForObserver();
    }

    public async Task StopObserving(Guid matchId) =>
        await Groups.RemoveFromGroupAsync(Context.ConnectionId, ObserverGroup(matchId));
}
