using BlackKnights.Application.Models;
using Mediator;
using BlackKnights.Contracts;

namespace BlackKnights.Application.Features.Game.Queries;

/// <summary>Lists running ranked and casual matches that can be observed. Private matches are not listed.</summary>
/// <remarks>Used by <c>GET /matches/live</c> (GetLiveMatches).</remarks>
public class GetLiveMatchesQuery : IRequest<IReadOnlyList<LiveMatchDto>>;
