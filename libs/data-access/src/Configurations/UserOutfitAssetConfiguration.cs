using Aisaka.DataAccess.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Aisaka.DataAccess.Configurations;

public class UserOutfitAssetConfiguration : IEntityTypeConfiguration<UserOutfitAsset>
{
    public void Configure(EntityTypeBuilder<UserOutfitAsset> entity)
    {
        entity
            .HasNoKey()
            .ToTable("user_outfit_asset");

        entity.HasIndex(e => e.OutfitId, "user_outfit_asset_outfit_id_index");

        entity.Property(e => e.AssetId).HasColumnName("asset_id");
        entity.Property(e => e.OutfitId).HasColumnName("outfit_id");
    }
}
