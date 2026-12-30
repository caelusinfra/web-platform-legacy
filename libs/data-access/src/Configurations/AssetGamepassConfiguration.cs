using Aisaka.DataAccess.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Aisaka.DataAccess.Configurations;

public class AssetGamepassConfiguration : IEntityTypeConfiguration<AssetGamepass>
{
    public void Configure(EntityTypeBuilder<AssetGamepass> entity)
    {
        entity.HasKey(e => e.AssetId).HasName("pk_asset_gamepass");

        entity.ToTable("asset_gamepass");

        entity.HasIndex(e => e.UniverseId, "idx_asset_gamepass_universe");

        entity.Property(e => e.AssetId)
            .ValueGeneratedNever()
            .HasColumnName("asset_id");
        entity.Property(e => e.CreatedAt)
            .HasDefaultValueSql("now()")
            .HasColumnType("timestamp without time zone")
            .HasColumnName("created_at");
        entity.Property(e => e.IsForSale).HasColumnName("is_for_sale");
        entity.Property(e => e.PriceRobux).HasColumnName("price_robux");
        entity.Property(e => e.Sales).HasColumnName("sales");
        entity.Property(e => e.UniverseId).HasColumnName("universe_id");
        entity.Property(e => e.UpdatedAt)
            .HasColumnType("timestamp without time zone")
            .HasColumnName("updated_at");

        entity.HasOne(d => d.Asset).WithOne(p => p.AssetGamepass)
            .HasForeignKey<AssetGamepass>(d => d.AssetId)
            .HasConstraintName("fk_asset_gamepass_asset");

        entity.HasOne(d => d.Universe).WithMany(p => p.AssetGamepasses)
            .HasForeignKey(d => d.UniverseId)
            .HasConstraintName("fk_asset_gamepass_universe");
    }
}
