using BlackKnights.Application.Interfaces;
using Mediator;

namespace BlackKnights.Application.Features.Game.Commands;

public class DeleteExpiredReplaysCommandHandler(IMatchReplayRepository replays, TimeProvider time)
    : IRequestHandler<DeleteExpiredReplaysCommand, int>
{
    public async ValueTask<int> Handle(DeleteExpiredReplaysCommand request, CancellationToken cancellationToken)
    {
        return await replays.DeleteExpiredAsync(time.GetUtcNow().UtcDateTime, cancellationToken);
    }
}
