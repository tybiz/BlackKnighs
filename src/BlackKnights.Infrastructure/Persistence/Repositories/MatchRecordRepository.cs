namespace BlackKnights.Infrastructure.Persistence.Repositories;

using Microsoft.EntityFrameworkCore;
using Application.Interfaces;
using Application.Models;
using Domain.Entities;
using BlackKnights.Core;
using BlackKnights.Contracts;

public class MatchRecordRepository(AppDbContext context)
    : RepositoryBase<MatchRecord>(context), IMatchRecordRepository
{
    /// <inheritdoc />
    public async Task CreateWithReplayAsync(MatchRecord match, MatchReplay replay, CancellationToken cancellationToken)
    {
        Set.Add(match);
        Context.Set<MatchReplay>().Add(replay);
        await Context.SaveChangesAsync(cancellationToken);
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<MatchHistoryEntry>> GetHistoryAsync(Guid userId, int skip, int take, DateTime nowUtc,
        CancellationToken cancellationToken)
    {
        var rows = await Set.AsNoTracking()
            .Where(m => m.Player0Id == userId || m.Player1Id == userId)
            .OrderByDescending(m => m.EndedAtUtc)
            .Skip(skip)
            .Take(take)
            .Select(m => new
            {
                Match = m,
                // Null when the user was deleted (users have a soft-delete query filter).
                Player0Name = m.Player0 != null ? m.Player0.Username : null,
                Player1Name = m.Player1 != null ? m.Player1.Username : null,
                ReplayAvailable = Context.Set<MatchReplay>().Any(r => r.MatchId == m.Id && r.ExpiresAtUtc > nowUtc),
            })
            .ToListAsync(cancellationToken);

        return rows.Select(r =>
        {
            var m = r.Match;
            var you = m.Player0Id == userId ? 0 : 1;
            var outcome = m.WinnerIndex is null ? MatchOutcome.Draw : m.WinnerIndex == you ? MatchOutcome.Win : MatchOutcome.Loss;
            return new MatchHistoryEntry(
                m.Id,
                m.Mode,
                m.EndedAtUtc,
                you,
                you == 0 ? m.Knight0Id : m.Knight1Id,
                you == 0 ? m.Player1Id : m.Player0Id,
                you == 0 ? r.Player1Name : r.Player0Name,
                you == 0 ? m.Knight1Id : m.Knight0Id,
                outcome,
                m.EndReason,
                m.Rounds,
                you == 0 ? m.Player0RatingBefore : m.Player1RatingBefore,
                you == 0 ? m.Player0RatingAfter : m.Player1RatingAfter,
                r.ReplayAvailable);
        }).ToArray();
    }
}
