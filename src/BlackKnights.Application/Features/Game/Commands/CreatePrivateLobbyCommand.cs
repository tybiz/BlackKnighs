using BlackKnights.Application.Interfaces;
using Mediator;

namespace BlackKnights.Application.Features.Game.Commands;

/// <summary>Opens a private match and returns its invite code.</summary>
/// <remarks>Used by the game hub (<c>CreatePrivateMatch</c>).</remarks>
public class CreatePrivateLobbyCommand : IRequest<PrivateLobby>
{
    public required Guid UserId { get; set; }
    public required string KnightId { get; set; }
}
