using Aisaka.DataAccess.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Aisaka.DataAccess.Configurations;

public class CollectibleSaleLogConfiguration : IEntityTypeConfiguration<CollectibleSaleLog>
{
    public void Configure(EntityTypeBuilder<CollectibleSaleLog> entity)
    {
        entity.HasKey(e => e.Id).HasName("collectible_sale_logs_pkey");

        entity.ToTable("collectible_sale_logs");

        entity.HasIndex(e => e.AssetId, "collectible_sale_logs_asset_id_index");

        entity.Property(e => e.Id).HasColumnName("id");
        entity.Property(e => e.Amount).HasColumnName("amount");
        entity.Property(e => e.AssetId).HasColumnName("asset_id");
        entity.Property(e => e.CreatedAt)
            .HasDefaultValueSql("CURRENT_TIMESTAMP")
            .HasColumnName("created_at");
    }
}
