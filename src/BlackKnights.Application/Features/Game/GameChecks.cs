using BlackKnights.Application.Game;
using BlackKnights.Application.Interfaces;
using BlackKnights.Core.Content;
using BlackKnights.Domain.Exceptions;

namespace BlackKnights.Application.Features.Game;

/// <summary>Checks shared by the queue and private lobby handlers.</summary>
internal static class GameChecks
{
    public static KnightDefinition Knight(IGameContent content, string knightId) =>
        content.FindKnight(knightId)
        ?? throw new BadRequestException($"Unknown knight '{knightId}'", ErrorCodes.UnknownKnight);

    /// <summary>A player can be in only one of: a match, the queue, an open lobby.</summary>
    public static async Task EnsureAvailableAsync(Guid userId, MatchRunner runner, IMatchmakingQueue queue,
        IPrivateLobbyStore lobbies, CancellationToken cancellationToken)
    {
        if (runner.IsInMatch(userId))
            throw new ConflictException("You are already in a match", ErrorCodes.AlreadyInMatch);
        if (await queue.ContainsAsync(userId, cancellationToken))
            throw new ConflictException("You are already in the queue", ErrorCodes.AlreadyQueued);
        if (await lobbies.HasLobbyAsync(userId, cancellationToken))
            throw new ConflictException("You already have an open private match", ErrorCodes.LobbyAlreadyOpen);
    }
}
