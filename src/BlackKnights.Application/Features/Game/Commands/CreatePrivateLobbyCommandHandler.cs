using BlackKnights.Application.Game;
using BlackKnights.Application.Interfaces;
using BlackKnights.Domain.Exceptions;
using Mediator;
using Microsoft.Extensions.Options;

namespace BlackKnights.Application.Features.Game.Commands;

public class CreatePrivateLobbyCommandHandler(IPrivateLobbyStore lobbies, IMatchmakingQueue queue, MatchRunner runner,
    IGameContent content, IOptions<GameSettings> settings) : IRequestHandler<CreatePrivateLobbyCommand, PrivateLobby>
{
    public async ValueTask<PrivateLobby> Handle(CreatePrivateLobbyCommand request, CancellationToken cancellationToken)
    {
        GameChecks.Knight(content, request.KnightId);
        await GameChecks.EnsureAvailableAsync(request.UserId, runner, queue, lobbies, cancellationToken);

        return await lobbies.TryCreateAsync(request.UserId, request.KnightId,
                   TimeSpan.FromMinutes(settings.Value.LobbyLifetimeMinutes), cancellationToken)
               ?? throw new ConflictException("You already have an open private match", ErrorCodes.LobbyAlreadyOpen);
    }
}
