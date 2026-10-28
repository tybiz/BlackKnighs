using System.Security.Cryptography;
using BlackKnights.Application.Interfaces;
using BlackKnights.Core;
using BlackKnights.Domain.Entities;
using BlackKnights.Domain.Exceptions;
using BlackKnights.Domain.Ranking;

namespace BlackKnights.Application.Game;

/// <summary>Builds the match setup (random seed and seats) for two players and starts it.</summary>
public sealed class MatchFactory(
    IUserRepository users,
    IPlayerProfileRepository profiles,
    IGameContent content,
    RankTable ranks,
    MatchRunner runner)
{
    public async Task<MatchSession> StartAsync(MatchMode mode, (Guid UserId, string KnightId) first,
        (Guid UserId, string KnightId) second, CancellationToken cancellationToken)
    {
        var seats = RandomNumberGenerator.GetInt32(2) == 0 ? new[] { first, second } : [second, first];

        var players = new SessionPlayer[2];
        var knights = new Core.Content.KnightDefinition[2];
        for (var i = 0; i < 2; i++)
        {
            var (userId, knightId) = seats[i];
            var user = await users.GetByIdAsync(userId, cancellationToken)
                       ?? throw new NotFoundException("User not found");
            var profile = await profiles.GetOrCreateAsync(userId, cancellationToken);
            knights[i] = content.FindKnight(knightId)
                         ?? throw new BadRequestException($"Unknown knight '{knightId}'", ErrorCodes.UnknownKnight);
            players[i] = new SessionPlayer(userId, user.Username, knightId, profile.DisplayRating, ranks.TierFor(profile.DisplayRating));
        }

        var seed = BitConverter.ToUInt64(RandomNumberGenerator.GetBytes(sizeof(ulong)));
        return await runner.StartAsync(mode, players[0], players[1], new MatchSetup(seed, content.Rules, knights));
    }
}
