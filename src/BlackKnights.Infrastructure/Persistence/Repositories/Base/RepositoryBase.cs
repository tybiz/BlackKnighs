namespace BlackKnights.Infrastructure.Persistence.Repositories;

using Microsoft.EntityFrameworkCore;
using Domain.Entities.Base;
using Domain.Exceptions;

public abstract class RepositoryBase<T>(AppDbContext context) where T : BaseEntity
{
    protected AppDbContext Context { get; } = context;
    protected DbSet<T> Set { get; } = context.Set<T>();

    /// <inheritdoc cref="BlackKnights.Application.Interfaces.Base.IBaseRepository{T}.GetByIdAsync"/>
    public virtual async Task<T?> GetByIdAsync(Guid id, CancellationToken cancellationToken)
    {
        return await Set.FirstOrDefaultAsync(e => e.Id == id, cancellationToken);
    }

    /// <inheritdoc cref="BlackKnights.Application.Interfaces.Base.IBaseRepository{T}.CreateAsync"/>
    public virtual async Task<T> CreateAsync(T entity, CancellationToken cancellationToken)
    {
        await Set.AddAsync(entity, cancellationToken);
        await Context.SaveChangesAsync(cancellationToken);
        return entity;
    }

    /// <inheritdoc cref="BlackKnights.Application.Interfaces.Base.IBaseRepository{T}.UpdateAsync"/>
    public virtual async Task<T> UpdateAsync(T entity, CancellationToken cancellationToken)
    {
        await Context.SaveChangesAsync(cancellationToken);
        return entity;
    }

    /// <inheritdoc cref="BlackKnights.Application.Interfaces.Base.IBaseRepository{T}.DeleteAsync"/>
    public virtual async Task DeleteAsync(Guid id, CancellationToken cancellationToken)
    {
        var entity = await GetByIdAsync(id, cancellationToken)
                     ?? throw new NotFoundException($"{typeof(T).Name} not found");

        Set.Remove(entity);
        await Context.SaveChangesAsync(cancellationToken);
    }
}