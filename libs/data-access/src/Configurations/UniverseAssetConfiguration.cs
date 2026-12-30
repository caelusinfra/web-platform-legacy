using Aisaka.DataAccess.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Aisaka.DataAccess.Configurations;

public class UniverseAssetConfiguration : IEntityTypeConfiguration<UniverseAsset>
{
    public void Configure(EntityTypeBuilder<UniverseAsset> entity)
    {
        entity
            .HasNoKey()
            .ToTable("universe_asset");

        entity.HasIndex(e => e.AssetId, "universe_asset_asset_id_index");

        entity.HasIndex(e => e.UniverseId, "universe_asset_universe_id_index");

        entity.Property(e => e.AssetId).HasColumnName("asset_id");
        entity.Property(e => e.UniverseId).HasColumnName("universe_id");
    }
}
