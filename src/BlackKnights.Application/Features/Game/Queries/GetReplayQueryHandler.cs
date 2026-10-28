using BlackKnights.Application.Game;
using BlackKnights.Application.Interfaces;
using BlackKnights.Domain.Exceptions;
using Mediator;

namespace BlackKnights.Application.Features.Game.Queries;

public class GetReplayQueryHandler(IMatchRecordRepository matches, IMatchReplayRepository replays, TimeProvider time)
    : IRequestHandler<GetReplayQuery, byte[]>
{
    public async ValueTask<byte[]> Handle(GetReplayQuery request, CancellationToken cancellationToken)
    {
        var match = await matches.GetByIdAsync(request.MatchId, cancellationToken)
                    ?? throw new NotFoundException("Match not found", ErrorCodes.MatchNotFound);
        if (match.PlayerIndexOf(request.UserId) is null)
            throw new ForbiddenException("Only players of the match can download its replay", ErrorCodes.NotInMatch);

        var replay = await replays.GetByMatchIdAsync(request.MatchId, cancellationToken);
        if (replay is null || replay.ExpiresAtUtc <= time.GetUtcNow().UtcDateTime)
            throw new NotFoundException("The replay has expired", ErrorCodes.ReplayNotAvailable);

        return ReplayCompression.Decompress(replay.Data);
    }
}
