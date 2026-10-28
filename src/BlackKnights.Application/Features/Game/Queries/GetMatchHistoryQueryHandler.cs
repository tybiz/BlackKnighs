using BlackKnights.Application.Interfaces;
using BlackKnights.Application.Models;
using Mediator;
using BlackKnights.Contracts;

namespace BlackKnights.Application.Features.Game.Queries;

public class GetMatchHistoryQueryHandler(IMatchRecordRepository matches, TimeProvider time)
    : IRequestHandler<GetMatchHistoryQuery, IReadOnlyList<MatchHistoryEntry>>
{
    public async ValueTask<IReadOnlyList<MatchHistoryEntry>> Handle(GetMatchHistoryQuery request, CancellationToken cancellationToken)
    {
        return await matches.GetHistoryAsync(request.UserId, (request.Page - 1) * request.PageSize, request.PageSize,
            time.GetUtcNow().UtcDateTime, cancellationToken);
    }
}
