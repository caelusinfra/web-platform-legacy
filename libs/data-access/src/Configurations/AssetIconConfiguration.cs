using Aisaka.DataAccess.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Aisaka.DataAccess.Configurations;

public class AssetIconConfiguration : IEntityTypeConfiguration<AssetIcon>
{
    public void Configure(EntityTypeBuilder<AssetIcon> entity)
    {
        entity.HasKey(e => e.Id).HasName("asset_icon_pkey");

        entity.ToTable("asset_icon");

        entity.HasIndex(e => e.AssetId, "asset_icon_asset_id_index");

        entity.Property(e => e.Id).HasColumnName("id");
        entity.Property(e => e.AssetId).HasColumnName("asset_id");
        entity.Property(e => e.ContentUrl)
            .HasMaxLength(512)
            .HasColumnName("content_url");
        entity.Property(e => e.CreatedAt)
            .HasDefaultValueSql("CURRENT_TIMESTAMP")
            .HasColumnName("created_at");
        entity.Property(e => e.ModerationStatus).HasColumnName("moderation_status");
        entity.Property(e => e.UpdatedAt)
            .HasDefaultValueSql("CURRENT_TIMESTAMP")
            .HasColumnName("updated_at");
    }
}
