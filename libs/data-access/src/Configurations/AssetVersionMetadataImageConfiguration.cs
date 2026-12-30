using Aisaka.DataAccess.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Aisaka.DataAccess.Configurations;

public class AssetVersionMetadataImageConfiguration : IEntityTypeConfiguration<AssetVersionMetadataImage>
{
    public void Configure(EntityTypeBuilder<AssetVersionMetadataImage> entity)
    {
        entity
            .HasNoKey()
            .ToTable("asset_version_metadata_image");

        entity.HasIndex(e => e.AssetVersionId, "asset_version_metadata_image_asset_version_id_unique").IsUnique();

        entity.Property(e => e.AssetVersionId).HasColumnName("asset_version_id");
        entity.Property(e => e.CreatedAt)
            .HasDefaultValueSql("CURRENT_TIMESTAMP")
            .HasColumnName("created_at");
        entity.Property(e => e.Hash)
            .HasMaxLength(64)
            .HasColumnName("hash");
        entity.Property(e => e.ImageFormat).HasColumnName("image_format");
        entity.Property(e => e.ResolutionX).HasColumnName("resolution_x");
        entity.Property(e => e.ResolutionY).HasColumnName("resolution_y");
        entity.Property(e => e.SizeBytes).HasColumnName("size_bytes");
    }
}
