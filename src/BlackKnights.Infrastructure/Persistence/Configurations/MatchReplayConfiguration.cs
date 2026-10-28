using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using BlackKnights.Domain.Entities;

namespace BlackKnights.Infrastructure.Persistence.Configurations;

public class MatchReplayConfiguration : IEntityTypeConfiguration<MatchReplay>
{
    public void Configure(EntityTypeBuilder<MatchReplay> builder)
    {
        builder.HasIndex(r => r.MatchId).IsUnique();
        builder.HasOne<MatchRecord>().WithOne().HasForeignKey<MatchReplay>(r => r.MatchId).OnDelete(DeleteBehavior.Cascade);
        builder.HasIndex(r => r.ExpiresAtUtc);
        builder.Property(r => r.Data).IsRequired();
    }
}
