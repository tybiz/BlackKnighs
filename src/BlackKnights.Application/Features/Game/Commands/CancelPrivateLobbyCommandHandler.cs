using BlackKnights.Application.Interfaces;
using Mediator;

namespace BlackKnights.Application.Features.Game.Commands;

public class CancelPrivateLobbyCommandHandler(IPrivateLobbyStore lobbies) : IRequestHandler<CancelPrivateLobbyCommand, bool>
{
    public async ValueTask<bool> Handle(CancelPrivateLobbyCommand request, CancellationToken cancellationToken)
    {
        return await lobbies.CancelAsync(request.UserId, cancellationToken);
    }
}
