namespace BlackKnights.Infrastructure.Persistence.Repositories;

using Microsoft.EntityFrameworkCore;
using Application.Interfaces;
using Domain.Entities;

public class MatchReplayRepository(AppDbContext context) : IMatchReplayRepository
{
    /// <inheritdoc />
    public async Task<MatchReplay?> GetByMatchIdAsync(Guid matchId, CancellationToken cancellationToken)
    {
        return await context.Set<MatchReplay>().AsNoTracking().FirstOrDefaultAsync(r => r.MatchId == matchId, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<int> DeleteExpiredAsync(DateTime nowUtc, CancellationToken cancellationToken)
    {
        return await context.Set<MatchReplay>().Where(r => r.ExpiresAtUtc <= nowUtc).ExecuteDeleteAsync(cancellationToken);
    }
}
