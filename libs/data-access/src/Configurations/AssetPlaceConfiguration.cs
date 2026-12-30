using Aisaka.DataAccess.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Aisaka.DataAccess.Configurations;

public class AssetPlaceConfiguration : IEntityTypeConfiguration<AssetPlace>
{
    public void Configure(EntityTypeBuilder<AssetPlace> entity)
    {
        entity
            .HasNoKey()
            .ToTable("asset_place");

        entity.Property(e => e.Access)
            .HasDefaultValue(1)
            .HasColumnName("access");
        entity.Property(e => e.AssetId).HasColumnName("asset_id");
        entity.Property(e => e.IsPublicDomain).HasColumnName("is_public_domain");
        entity.Property(e => e.IsVipEnabled).HasColumnName("is_vip_enabled");
        entity.Property(e => e.MaxPlayerCount)
            .HasDefaultValue(10)
            .HasColumnName("max_player_count");
        entity.Property(e => e.ServerFillMode)
            .HasDefaultValue(1)
            .HasColumnName("server_fill_mode");
        entity.Property(e => e.ServerSlotSize).HasColumnName("server_slot_size");
        entity.Property(e => e.VipPrice).HasColumnName("vip_price");
        entity.Property(e => e.VisitCount)
            .HasDefaultValueSql("'0'::bigint")
            .HasColumnName("visit_count");
    }
}
