using BlackKnights.Application.Game;
using BlackKnights.Application.Models;
using BlackKnights.Domain.Entities;
using Mediator;
using BlackKnights.Core;
using BlackKnights.Contracts;

namespace BlackKnights.Application.Features.Game.Queries;

public class GetLiveMatchesQueryHandler(MatchRunner runner) : IRequestHandler<GetLiveMatchesQuery, IReadOnlyList<LiveMatchDto>>
{
    public ValueTask<IReadOnlyList<LiveMatchDto>> Handle(GetLiveMatchesQuery request, CancellationToken cancellationToken)
    {
        IReadOnlyList<LiveMatchDto> matches = runner.Sessions
            .Where(s => s.Mode != MatchMode.Private && !s.IsFinished)
            .OrderBy(s => s.StartsAtUtc)
            .Select(s => new LiveMatchDto(s.Id, s.Mode, s.PlayerDtos(), s.Round, s.StartsAtUtc))
            .ToArray();
        return ValueTask.FromResult(matches);
    }
}
