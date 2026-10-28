using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using BlackKnights.Domain.Entities;

namespace BlackKnights.Infrastructure.Persistence.Configurations;

public class MatchRecordConfiguration : IEntityTypeConfiguration<MatchRecord>
{
    public void Configure(EntityTypeBuilder<MatchRecord> builder)
    {
        builder.Property(m => m.Mode).HasConversion<string>().HasMaxLength(16);
        builder.Property(m => m.Knight0Id).IsRequired().HasMaxLength(64);
        builder.Property(m => m.Knight1Id).IsRequired().HasMaxLength(64);
        builder.Property(m => m.EndReason).IsRequired().HasMaxLength(32);

        // Users are soft-deleted, so their matches stay.
        builder.HasOne(m => m.Player0).WithMany().HasForeignKey(m => m.Player0Id).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(m => m.Player1).WithMany().HasForeignKey(m => m.Player1Id).OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(m => new { m.Player0Id, m.EndedAtUtc });
        builder.HasIndex(m => new { m.Player1Id, m.EndedAtUtc });
    }
}
