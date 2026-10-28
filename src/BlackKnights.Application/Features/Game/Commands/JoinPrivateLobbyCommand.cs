using Mediator;

namespace BlackKnights.Application.Features.Game.Commands;

/// <summary>Joins a private match by its invite code and starts it.</summary>
/// <remarks>Used by the game hub (<c>JoinPrivateMatch</c>). Returns the match id.</remarks>
public class JoinPrivateLobbyCommand : IRequest<Guid>
{
    public required Guid UserId { get; set; }
    public required string Code { get; set; }
    public required string KnightId { get; set; }
}
