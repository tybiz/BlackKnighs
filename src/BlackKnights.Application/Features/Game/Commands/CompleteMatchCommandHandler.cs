using BlackKnights.Application.Game;
using BlackKnights.Application.Interfaces;
using BlackKnights.Application.Models;
using BlackKnights.Domain.Entities;
using BlackKnights.Domain.Ranking;
using Mediator;
using Microsoft.Extensions.Options;
using BlackKnights.Core;

namespace BlackKnights.Application.Features.Game.Commands;

public class CompleteMatchCommandHandler(IPlayerProfileRepository profiles, IMatchRecordRepository matches,
    RankTable ranks, IOptions<GameSettings> gameSettings, IOptions<RankingSettings> rankingSettings)
    : IRequestHandler<CompleteMatchCommand, MatchCompletion>
{
    public async ValueTask<MatchCompletion> Handle(CompleteMatchCommand request, CancellationToken cancellationToken)
    {
        var players = new[]
        {
            await profiles.GetOrCreateAsync(request.PlayerIds[0], cancellationToken),
            await profiles.GetOrCreateAsync(request.PlayerIds[1], cancellationToken),
        };
        var before = players.Select(p => p.DisplayRating).ToArray();
        var winner = request.Result.Winner;

        // Only decided ranked matches move the rating; draws change nothing.
        Glicko2Rating[]? newRatings = null;
        if (request.Mode == MatchMode.Ranked && winner is not null)
        {
            var (a, b) = Glicko2.UpdatePair(players[0].Glicko, players[1].Glicko, winner == 0 ? 1 : 0, rankingSettings.Value.Tau);
            newRatings = [a, b];
        }

        var outcomes = new MatchOutcome[2];
        for (var i = 0; i < 2; i++)
        {
            outcomes[i] = winner is null ? MatchOutcome.Draw : winner == i ? MatchOutcome.Win : MatchOutcome.Loss;
            players[i].RecordMatch(request.Mode, outcomes[i], newRatings?[i]);
        }

        var rated = newRatings is not null;
        var record = new MatchRecord
        {
            Id = request.MatchId,
            Mode = request.Mode,
            Player0Id = request.PlayerIds[0],
            Player1Id = request.PlayerIds[1],
            Knight0Id = request.KnightIds[0],
            Knight1Id = request.KnightIds[1],
            WinnerIndex = winner,
            EndReason = request.Result.Reason.ToString(),
            Rounds = request.Rounds,
            StartedAtUtc = request.StartedAtUtc,
            EndedAtUtc = request.EndedAtUtc,
            Player0RatingBefore = rated ? before[0] : null,
            Player0RatingAfter = rated ? players[0].DisplayRating : null,
            Player1RatingBefore = rated ? before[1] : null,
            Player1RatingAfter = rated ? players[1].DisplayRating : null,
        };
        var replay = new MatchReplay
        {
            MatchId = request.MatchId,
            Data = ReplayCompression.Compress(request.Log),
            ExpiresAtUtc = request.EndedAtUtc.AddDays(gameSettings.Value.ReplayRetentionDays),
        };
        // Saves the profile changes above in the same transaction.
        await matches.CreateWithReplayAsync(record, replay, cancellationToken);

        return new MatchCompletion(players.Select((p, i) => new MatchPlayerCompletion(
            p.UserId,
            outcomes[i],
            rated ? before[i] : null,
            rated ? p.DisplayRating : null,
            ranks.TierFor(p.DisplayRating))).ToArray());
    }
}
