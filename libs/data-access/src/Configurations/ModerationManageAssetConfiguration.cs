using Aisaka.DataAccess.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Aisaka.DataAccess.Configurations;

public class ModerationManageAssetConfiguration : IEntityTypeConfiguration<ModerationManageAsset>
{
    public void Configure(EntityTypeBuilder<ModerationManageAsset> entity)
    {
        entity.HasKey(e => e.Id).HasName("moderation_manage_asset_pkey");

        entity.ToTable("moderation_manage_asset");

        entity.Property(e => e.Id).HasColumnName("id");
        entity.Property(e => e.Action).HasColumnName("action");
        entity.Property(e => e.ActorId).HasColumnName("actor_id");
        entity.Property(e => e.AssetId).HasColumnName("asset_id");
        entity.Property(e => e.CreatedAt)
            .HasDefaultValueSql("CURRENT_TIMESTAMP")
            .HasColumnName("created_at");
    }
}
