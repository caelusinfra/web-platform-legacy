using Aisaka.DataAccess.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Aisaka.DataAccess.Configurations;

public class ModerationUpdateProductConfiguration : IEntityTypeConfiguration<ModerationUpdateProduct>
{
    public void Configure(EntityTypeBuilder<ModerationUpdateProduct> entity)
    {
        entity.HasKey(e => e.Id).HasName("moderation_update_product_pkey");

        entity.ToTable("moderation_update_product");

        entity.Property(e => e.Id).HasColumnName("id");
        entity.Property(e => e.ActorId).HasColumnName("actor_id");
        entity.Property(e => e.AssetId).HasColumnName("asset_id");
        entity.Property(e => e.CreatedAt)
            .HasDefaultValueSql("CURRENT_TIMESTAMP")
            .HasColumnName("created_at");
        entity.Property(e => e.IsForSale).HasColumnName("is_for_sale");
        entity.Property(e => e.IsLimited).HasColumnName("is_limited");
        entity.Property(e => e.IsLimitedUnique).HasColumnName("is_limited_unique");
        entity.Property(e => e.MaxCopies).HasColumnName("max_copies");
        entity.Property(e => e.OffsaleAt).HasColumnName("offsale_at");
        entity.Property(e => e.PriceInRobux).HasColumnName("price_in_robux");
        entity.Property(e => e.PriceInTickets).HasColumnName("price_in_tickets");
    }
}
