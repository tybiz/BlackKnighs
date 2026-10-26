namespace BlackKnights.Domain.Entities.Base;

public abstract class BaseEntity
{
    public Guid Id { get; private set; } = Guid.CreateVersion7();
    public DateTime CreatedAtUtc { get; private set; } = DateTime.UtcNow;
}