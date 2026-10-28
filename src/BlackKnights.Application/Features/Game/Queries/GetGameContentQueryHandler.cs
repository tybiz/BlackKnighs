using BlackKnights.Application.Interfaces;
using BlackKnights.Application.Models;
using Mediator;
using BlackKnights.Contracts;

namespace BlackKnights.Application.Features.Game.Queries;

public class GetGameContentQueryHandler(IGameContent content) : IRequestHandler<GetGameContentQuery, GameContentResponse>
{
    public ValueTask<GameContentResponse> Handle(GetGameContentQuery request, CancellationToken cancellationToken)
    {
        return ValueTask.FromResult(new GameContentResponse(content.Rules, content.Knights));
    }
}
