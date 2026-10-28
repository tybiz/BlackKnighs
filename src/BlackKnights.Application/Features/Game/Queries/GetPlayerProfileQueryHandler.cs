using BlackKnights.Application.Interfaces;
using BlackKnights.Application.Models;
using BlackKnights.Domain.Ranking;
using Mediator;
using BlackKnights.Contracts;

namespace BlackKnights.Application.Features.Game.Queries;

public class GetPlayerProfileQueryHandler(IUserRepository users, IPlayerProfileRepository profiles, RankTable ranks)
    : IRequestHandler<GetPlayerProfileQuery, PlayerProfileResponse?>
{
    public async ValueTask<PlayerProfileResponse?> Handle(GetPlayerProfileQuery request, CancellationToken cancellationToken)
    {
        var user = request.UserId is { } id
            ? await users.GetByIdAsync(id, cancellationToken)
            : request.Username is { } name ? await users.GetByUsernameAsync(name, cancellationToken) : null;
        if (user is null) return null;

        var profile = await profiles.GetOrCreateAsync(user.Id, cancellationToken);
        return profile.ToResponse(user.Username, ranks);
    }
}
