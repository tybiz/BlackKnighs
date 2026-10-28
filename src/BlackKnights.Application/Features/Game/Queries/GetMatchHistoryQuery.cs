using BlackKnights.Application.Models;
using Mediator;
using BlackKnights.Contracts;

namespace BlackKnights.Application.Features.Game.Queries;

/// <summary>Gets my finished matches, newest first.</summary>
/// <remarks>Used by <c>GET /matches/me</c> (GetMyMatches).</remarks>
public class GetMatchHistoryQuery : IRequest<IReadOnlyList<MatchHistoryEntry>>
{
    public required Guid UserId { get; set; }
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 20;
}
