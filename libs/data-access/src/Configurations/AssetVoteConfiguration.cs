using Aisaka.DataAccess.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Aisaka.DataAccess.Configurations;

public class AssetVoteConfiguration : IEntityTypeConfiguration<AssetVote>
{
    public void Configure(EntityTypeBuilder<AssetVote> entity)
    {
        entity.HasKey(e => e.Id).HasName("asset_vote_pkey");

        entity.ToTable("asset_vote");

        entity.Property(e => e.Id).HasColumnName("id");
        entity.Property(e => e.AssetId).HasColumnName("asset_id");
        entity.Property(e => e.CreatedAt)
            .HasDefaultValueSql("CURRENT_TIMESTAMP")
            .HasColumnName("created_at");
        entity.Property(e => e.Type).HasColumnName("type");
        entity.Property(e => e.UpdatedAt)
            .HasDefaultValueSql("CURRENT_TIMESTAMP")
            .HasColumnName("updated_at");
        entity.Property(e => e.UserId).HasColumnName("user_id");
    }
}
