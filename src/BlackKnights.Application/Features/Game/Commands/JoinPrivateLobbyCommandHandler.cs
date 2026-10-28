using BlackKnights.Application.Game;
using BlackKnights.Application.Interfaces;
using BlackKnights.Domain.Entities;
using BlackKnights.Domain.Exceptions;
using Mediator;
using BlackKnights.Core;

namespace BlackKnights.Application.Features.Game.Commands;

public class JoinPrivateLobbyCommandHandler(IPrivateLobbyStore lobbies, IMatchmakingQueue queue, MatchRunner runner,
    IGameContent content, MatchFactory matchFactory) : IRequestHandler<JoinPrivateLobbyCommand, Guid>
{
    public async ValueTask<Guid> Handle(JoinPrivateLobbyCommand request, CancellationToken cancellationToken)
    {
        GameChecks.Knight(content, request.KnightId);
        var code = request.Code.Trim().ToUpperInvariant();

        var lobby = await lobbies.FindAsync(code, cancellationToken)
                    ?? throw new NotFoundException("No open private match with this code", ErrorCodes.LobbyNotFound);
        if (lobby.HostId == request.UserId)
            throw new BadRequestException("You can't join your own private match", ErrorCodes.CannotJoinOwnLobby);

        await GameChecks.EnsureAvailableAsync(request.UserId, runner, queue, lobbies, cancellationToken);
        lobby = await lobbies.TakeAsync(code, cancellationToken)
                ?? throw new NotFoundException("No open private match with this code", ErrorCodes.LobbyNotFound);

        var session = await matchFactory.StartAsync(MatchMode.Private,
            (lobby.HostId, lobby.KnightId), (request.UserId, request.KnightId), cancellationToken);
        return session.Id;
    }
}
