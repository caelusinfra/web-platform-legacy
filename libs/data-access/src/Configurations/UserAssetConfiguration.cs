using Aisaka.DataAccess.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Aisaka.DataAccess.Configurations;

public class UserAssetConfiguration : IEntityTypeConfiguration<UserAsset>
{
    public void Configure(EntityTypeBuilder<UserAsset> entity)
    {
        entity.HasKey(e => e.Id).HasName("user_asset_pkey");

        entity.ToTable("user_asset");

        entity.HasIndex(e => e.AssetId, "user_asset_asset_id");

        entity.HasIndex(e => e.AssetId, "user_asset_asset_id_index");

        entity.HasIndex(e => new { e.AssetId, e.Id }, "user_asset_asset_id_uaid");

        entity.HasIndex(e => new { e.Id, e.AssetId }, "user_asset_id_asset_id_index");

        entity.HasIndex(e => e.Id, "user_asset_id_index");

        entity.HasIndex(e => new { e.AssetId, e.Price }, "user_asset_lowest_price_assetid").HasFilter("((price > 0) AND (price IS NOT NULL))");

        entity.HasIndex(e => e.UserId, "user_asset_user_id_index");

        entity.Property(e => e.Id).HasColumnName("id");
        entity.Property(e => e.AssetId).HasColumnName("asset_id");
        entity.Property(e => e.CreatedAt)
            .HasDefaultValueSql("CURRENT_TIMESTAMP")
            .HasColumnName("created_at");
        entity.Property(e => e.Price)
            .HasDefaultValueSql("'0'::bigint")
            .HasColumnName("price");
        entity.Property(e => e.Serial).HasColumnName("serial");
        entity.Property(e => e.UpdatedAt)
            .HasDefaultValueSql("CURRENT_TIMESTAMP")
            .HasColumnName("updated_at");
        entity.Property(e => e.UserId).HasColumnName("user_id");
    }
}
