using Aisaka.DataAccess.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Aisaka.DataAccess.Configurations;

public class ModerationMigrateAssetConfiguration : IEntityTypeConfiguration<ModerationMigrateAsset>
{
    public void Configure(EntityTypeBuilder<ModerationMigrateAsset> entity)
    {
        entity.HasKey(e => e.Id).HasName("moderation_migrate_asset_pkey");

        entity.ToTable("moderation_migrate_asset");

        entity.Property(e => e.Id).HasColumnName("id");
        entity.Property(e => e.ActorId).HasColumnName("actor_id");
        entity.Property(e => e.AssetId).HasColumnName("asset_id");
        entity.Property(e => e.CreatedAt)
            .HasDefaultValueSql("CURRENT_TIMESTAMP")
            .HasColumnName("created_at");
        entity.Property(e => e.RobloxAssetId).HasColumnName("roblox_asset_id");
    }
}
