using Aisaka.DataAccess.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Aisaka.DataAccess.Configurations;

public class AssetMediumConfiguration : IEntityTypeConfiguration<AssetMedium>
{
    public void Configure(EntityTypeBuilder<AssetMedium> entity)
    {
        entity.HasKey(e => e.Id).HasName("asset_media_pkey");

        entity.ToTable("asset_media");

        entity.Property(e => e.Id).HasColumnName("id");
        entity.Property(e => e.AssetId).HasColumnName("asset_id");
        entity.Property(e => e.AssetType).HasColumnName("asset_type");
        entity.Property(e => e.CreatedAt)
            .HasDefaultValueSql("CURRENT_TIMESTAMP")
            .HasColumnName("created_at");
        entity.Property(e => e.IsApproved).HasColumnName("is_approved");
        entity.Property(e => e.MediaAssetId).HasColumnName("media_asset_id");
        entity.Property(e => e.MediaVideoHash)
            .HasMaxLength(128)
            .HasDefaultValueSql("NULL::character varying")
            .HasColumnName("media_video_hash");
        entity.Property(e => e.MediaVideoTitle)
            .HasMaxLength(128)
            .HasDefaultValueSql("NULL::character varying")
            .HasColumnName("media_video_title");
        entity.Property(e => e.UpdatedAt)
            .HasDefaultValueSql("CURRENT_TIMESTAMP")
            .HasColumnName("updated_at");
    }
}
