using System.Security.Claims;
using BlackKnights.Api.Extensions;
using BlackKnights.Application.Features.Game.Queries;
using BlackKnights.Application.Models;
using Mediator;
using BlackKnights.Contracts;

namespace BlackKnights.Api.Endpoints;

public static class GameEndpoints
{
    public static void MapGameEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapGet("/content", async (IMediator mediator, CancellationToken ct) =>
                Results.Ok(await mediator.Send(new GetGameContentQuery(), ct)))
            .WithTags("Game")
            .WithName("GetContent")
            .WithSummary("Get rules and knights")
            .WithDescription("The ruleset and knight definitions the server plays with (same JSON as `content/`).")
            .Produces<GameContentResponse>();

        var players = app.MapGroup("/players").RequireAuthorization().WithTags("Players");

        players.MapGet("/me", async (ClaimsPrincipal principal, IMediator mediator, CancellationToken ct) =>
            {
                var profile = await mediator.Send(new GetPlayerProfileQuery { UserId = principal.GetUserId() }, ct);
                return profile == null ? Results.NotFound() : Results.Ok(profile);
            })
            .WithName("GetMyProfile")
            .WithSummary("Get my rating and stats")
            .WithDescription("`rating` is the conservative Glicko-2 estimate (rating − 2·deviation); `rank` follows from it.")
            .Produces<PlayerProfileResponse>()
            .Produces(StatusCodes.Status404NotFound);

        players.MapGet("/{username}", async (string username, IMediator mediator, CancellationToken ct) =>
            {
                var profile = await mediator.Send(new GetPlayerProfileQuery { Username = username }, ct);
                return profile == null ? Results.NotFound() : Results.Ok(profile);
            })
            .WithName("GetPlayer")
            .WithSummary("Get a player's rating and stats")
            .Produces<PlayerProfileResponse>()
            .Produces(StatusCodes.Status404NotFound);

        var matches = app.MapGroup("/matches").RequireAuthorization().WithTags("Matches");

        matches.MapGet("/me", async (ClaimsPrincipal principal, IMediator mediator, CancellationToken ct,
                int page = 1, int pageSize = 20) =>
                Results.Ok(await mediator.Send(new GetMatchHistoryQuery
                {
                    UserId = principal.GetUserId(),
                    Page = page,
                    PageSize = pageSize
                }, ct)))
            .WithName("GetMyMatches")
            .WithSummary("Get my match history")
            .WithDescription("Newest first. `replayAvailable` is false once the replay expired (after 7 days).")
            .Produces<IReadOnlyList<MatchHistoryEntry>>()
            .ProducesErrors(400);

        matches.MapGet("/live", async (IMediator mediator, CancellationToken ct) =>
                Results.Ok(await mediator.Send(new GetLiveMatchesQuery(), ct)))
            .WithName("GetLiveMatches")
            .WithSummary("List live matches")
            .WithDescription("Running ranked and casual matches. Watch one with the hub method `Observe(matchId)`.")
            .Produces<IReadOnlyList<LiveMatchDto>>();

        matches.MapGet("/{matchId:guid}/replay", async (Guid matchId, ClaimsPrincipal principal, IMediator mediator,
                CancellationToken ct) =>
            {
                var replay = await mediator.Send(new GetReplayQuery { UserId = principal.GetUserId(), MatchId = matchId }, ct);
                return Results.Bytes(replay, "application/json");
            })
            .WithName("GetReplay")
            .WithSummary("Download a replay")
            .WithDescription("The Core match log JSON (`MatchLogSerializer`); replay it with `MatchReplayer`. " +
                             "Only for players of the match, for 7 days.")
            .Produces(StatusCodes.Status200OK, contentType: "application/json")
            .ProducesErrors(403, 404);
    }
}
