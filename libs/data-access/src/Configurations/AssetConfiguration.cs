using Aisaka.DataAccess.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Aisaka.DataAccess.Configurations;

public class AssetConfiguration : IEntityTypeConfiguration<Asset>
{
    public void Configure(EntityTypeBuilder<Asset> entity)
    {
        entity.HasKey(e => e.Id).HasName("asset_pkey");

        entity.ToTable("asset");

        entity.HasIndex(e => e.AssetType, "asset_asset_type_index");

        entity.HasIndex(e => new { e.CreatorId, e.CreatorType }, "asset_is_for_sale_creator_idx").HasFilter("(is_for_sale OR is_limited)");

        entity.HasIndex(e => new { e.CreatorId, e.CreatorType, e.AssetType }, "asset_is_for_sale_creator_type_idx").HasFilter("(is_for_sale OR is_limited)");

        entity.HasIndex(e => e.IsLimited, "asset_is_limited_index");

        entity.HasIndex(e => e.RobloxAssetId, "asset_roblox_asset_id_index");

        entity.Property(e => e.Id).HasColumnName("id");
        entity.Property(e => e.AssetGenre).HasColumnName("asset_genre");
        entity.Property(e => e.AssetType).HasColumnName("asset_type");
        entity.Property(e => e.CommentsEnabled).HasColumnName("comments_enabled");
        entity.Property(e => e.CreatedAt)
            .HasDefaultValueSql("CURRENT_TIMESTAMP")
            .HasColumnName("created_at");
        entity.Property(e => e.CreatorId).HasColumnName("creator_id");
        entity.Property(e => e.CreatorType).HasColumnName("creator_type");
        entity.Property(e => e.Description)
            .HasMaxLength(4096)
            .HasDefaultValueSql("NULL::character varying")
            .HasColumnName("description");
        entity.Property(e => e.Is18Plus).HasColumnName("is_18_plus");
        entity.Property(e => e.IsForSale).HasColumnName("is_for_sale");
        entity.Property(e => e.IsLimited).HasColumnName("is_limited");
        entity.Property(e => e.IsLimitedUnique).HasColumnName("is_limited_unique");
        entity.Property(e => e.ModerationStatus).HasColumnName("moderation_status");
        entity.Property(e => e.Name)
            .HasMaxLength(255)
            .HasColumnName("name");
        entity.Property(e => e.OffsaleAt).HasColumnName("offsale_at");
        entity.Property(e => e.PriceRobux).HasColumnName("price_robux");
        entity.Property(e => e.PriceTix).HasColumnName("price_tix");
        entity.Property(e => e.RecentAveragePrice).HasColumnName("recent_average_price");
        entity.Property(e => e.RobloxAssetId).HasColumnName("roblox_asset_id");
        entity.Property(e => e.SaleCount)
            .HasDefaultValueSql("'0'::bigint")
            .HasColumnName("sale_count");
        entity.Property(e => e.SerialCount).HasColumnName("serial_count");
        entity.Property(e => e.UpdatedAt)
            .HasDefaultValueSql("CURRENT_TIMESTAMP")
            .HasColumnName("updated_at");
    }
}
