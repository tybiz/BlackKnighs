using BlackKnights.Application.Interfaces;
using Mediator;

namespace BlackKnights.Application.Features.Game.Commands;

public class LeaveQueueCommandHandler(IMatchmakingQueue queue) : IRequestHandler<LeaveQueueCommand, bool>
{
    public async ValueTask<bool> Handle(LeaveQueueCommand request, CancellationToken cancellationToken)
    {
        return await queue.RemoveAsync(request.UserId, cancellationToken);
    }
}
