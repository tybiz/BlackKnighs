using BlackKnights.Application.Models;
using Mediator;
using BlackKnights.Contracts;

namespace BlackKnights.Application.Features.Game.Queries;

/// <summary>Gets a player's rating, rank and statistics by user id or username.</summary>
/// <remarks>Used by <c>GET /players/me</c> (GetMyProfile) and <c>GET /players/{username}</c> (GetPlayer).</remarks>
public class GetPlayerProfileQuery : IRequest<PlayerProfileResponse?>
{
    public Guid? UserId { get; set; }
    public string? Username { get; set; }
}
