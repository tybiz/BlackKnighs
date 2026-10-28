using BlackKnights.Application.Game;
using BlackKnights.Application.Interfaces;
using BlackKnights.Domain.Exceptions;
using Mediator;

namespace BlackKnights.Application.Features.Game.Commands;

public class JoinQueueCommandHandler(IMatchmakingQueue queue, IPrivateLobbyStore lobbies, MatchRunner runner,
    IGameContent content, IPlayerProfileRepository profiles, TimeProvider time) : IRequestHandler<JoinQueueCommand, Unit>
{
    public async ValueTask<Unit> Handle(JoinQueueCommand request, CancellationToken cancellationToken)
    {
        GameChecks.Knight(content, request.KnightId);
        await GameChecks.EnsureAvailableAsync(request.UserId, runner, queue, lobbies, cancellationToken);

        var profile = await profiles.GetOrCreateAsync(request.UserId, cancellationToken);
        var entry = new QueueEntry(request.UserId, request.Mode, request.KnightId, profile.Rating, time.GetUtcNow().UtcDateTime);
        if (!await queue.TryEnqueueAsync(entry, cancellationToken))
            throw new ConflictException("You are already in the queue", ErrorCodes.AlreadyQueued);

        return Unit.Value;
    }
}
