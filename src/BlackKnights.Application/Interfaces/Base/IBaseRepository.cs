using BlackKnights.Domain.Entities.Base;

namespace BlackKnights.Application.Interfaces.Base;

/// <summary>Base repository for entities.</summary>
public interface IBaseRepository<T> where T : BaseEntity
{
    /// <summary>Gets the entity by id.</summary>
    /// <returns>The entity, or null if not found.</returns>
    Task<T?> GetByIdAsync(Guid id, CancellationToken cancellationToken);
    /// <summary>Creates the entity.</summary>
    Task<T> CreateAsync(T entity, CancellationToken cancellationToken);
    /// <summary>Saves changes to the entity.</summary>
    Task<T> UpdateAsync(T entity, CancellationToken cancellationToken);
    /// <summary>Deletes the entity by id.</summary>
    Task DeleteAsync(Guid id, CancellationToken cancellationToken);
}