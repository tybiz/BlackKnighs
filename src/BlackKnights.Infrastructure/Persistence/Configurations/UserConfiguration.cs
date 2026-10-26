using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using BlackKnights.Domain.Entities;

namespace BlackKnights.Infrastructure.Persistence.Configurations;

public class UserConfiguration : IEntityTypeConfiguration<User>
{
    public void Configure(EntityTypeBuilder<User> builder)
    {
        builder.HasQueryFilter(u => !u.IsDeleted);

        builder.Property(u => u.Username).IsRequired().HasMaxLength(50).HasColumnType("citext");
        builder.Property(u => u.Email).IsRequired().HasMaxLength(254).HasColumnType("citext");
        builder.Property(u => u.PendingEmail).HasMaxLength(254).HasColumnType("citext");
        builder.Property(u => u.HashedPassword).IsRequired().HasMaxLength(200);

        builder.HasIndex(u => u.Email).IsUnique().HasFilter("\"is_deleted\" = false");
        builder.HasIndex(u => u.Username).IsUnique().HasFilter("\"is_deleted\" = false");
    }
}