using Aisaka.DataAccess.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Aisaka.DataAccess.Configurations;

public class AssetPackageConfiguration : IEntityTypeConfiguration<AssetPackage>
{
    public void Configure(EntityTypeBuilder<AssetPackage> entity)
    {
        entity
            .HasNoKey()
            .ToTable("asset_package");

        entity.HasIndex(e => new { e.PackageAssetId, e.AssetId }, "asset_package_package_asset_id_asset_id_unique").IsUnique();

        entity.Property(e => e.AssetId).HasColumnName("asset_id");
        entity.Property(e => e.PackageAssetId).HasColumnName("package_asset_id");
    }
}
