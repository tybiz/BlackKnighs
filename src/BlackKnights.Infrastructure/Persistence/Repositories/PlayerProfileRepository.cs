namespace BlackKnights.Infrastructure.Persistence.Repositories;

using Microsoft.EntityFrameworkCore;
using Npgsql;
using Application.Interfaces;
using Domain.Entities;

public class PlayerProfileRepository(AppDbContext context)
    : RepositoryBase<PlayerProfile>(context), IPlayerProfileRepository
{
    /// <inheritdoc />
    public async Task<PlayerProfile> GetOrCreateAsync(Guid userId, CancellationToken cancellationToken)
    {
        var existing = await Set.FirstOrDefaultAsync(p => p.UserId == userId, cancellationToken);
        if (existing != null)
            return existing;

        var profile = new PlayerProfile { UserId = userId };
        Set.Add(profile);
        try
        {
            await Context.SaveChangesAsync(cancellationToken);
            return profile;
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            // Another request created it at the same time.
            Context.Entry(profile).State = EntityState.Detached;
            return await Set.FirstAsync(p => p.UserId == userId, cancellationToken);
        }
    }
}
