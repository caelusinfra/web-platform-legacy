using Aisaka.DataAccess.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Aisaka.DataAccess.Configurations;

public class AssetVersionConfiguration : IEntityTypeConfiguration<AssetVersion>
{
    public void Configure(EntityTypeBuilder<AssetVersion> entity)
    {
        entity.HasKey(e => e.Id).HasName("asset_version_pkey");

        entity.ToTable("asset_version");

        entity.HasIndex(e => e.AssetId, "asset_version_asset_id_index");

        entity.Property(e => e.Id).HasColumnName("id");
        entity.Property(e => e.AssetId).HasColumnName("asset_id");
        entity.Property(e => e.ContentId).HasColumnName("content_id");
        entity.Property(e => e.ContentUrl)
            .HasMaxLength(512)
            .HasDefaultValueSql("NULL::character varying")
            .HasColumnName("content_url");
        entity.Property(e => e.CreatedAt)
            .HasDefaultValueSql("CURRENT_TIMESTAMP")
            .HasColumnName("created_at");
        entity.Property(e => e.CreatorId).HasColumnName("creator_id");
        entity.Property(e => e.UpdatedAt)
            .HasDefaultValueSql("CURRENT_TIMESTAMP")
            .HasColumnName("updated_at");
        entity.Property(e => e.VersionNumber).HasColumnName("version_number");
    }
}
