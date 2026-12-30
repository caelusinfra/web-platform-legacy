using Aisaka.DataAccess.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Aisaka.DataAccess.Configurations;

public class AssetAdvertisementConfiguration : IEntityTypeConfiguration<AssetAdvertisement>
{
    public void Configure(EntityTypeBuilder<AssetAdvertisement> entity)
    {
        entity.HasKey(e => e.Id).HasName("asset_advertisement_pkey");

        entity.ToTable("asset_advertisement");

        entity.HasIndex(e => new { e.TargetId, e.TargetType }, "asset_advertisement_target_id_target_type_index");

        entity.HasIndex(e => e.UpdatedAt, "asset_advertisement_updated_at_index");

        entity.Property(e => e.Id).HasColumnName("id");
        entity.Property(e => e.AdvertisementAssetId).HasColumnName("advertisement_asset_id");
        entity.Property(e => e.AdvertisementType).HasColumnName("advertisement_type");
        entity.Property(e => e.BidAmountRobuxAll)
            .HasDefaultValueSql("'0'::bigint")
            .HasColumnName("bid_amount_robux_all");
        entity.Property(e => e.BidAmountRobuxLastRun)
            .HasDefaultValueSql("'0'::bigint")
            .HasColumnName("bid_amount_robux_last_run");
        entity.Property(e => e.BidAmountTixAll)
            .HasDefaultValueSql("'0'::bigint")
            .HasColumnName("bid_amount_tix_all");
        entity.Property(e => e.BidAmountTixLastRun)
            .HasDefaultValueSql("'0'::bigint")
            .HasColumnName("bid_amount_tix_last_run");
        entity.Property(e => e.ClicksAll)
            .HasDefaultValueSql("'0'::bigint")
            .HasColumnName("clicks_all");
        entity.Property(e => e.ClicksLastRun)
            .HasDefaultValueSql("'0'::bigint")
            .HasColumnName("clicks_last_run");
        entity.Property(e => e.CreatedAt)
            .HasDefaultValueSql("CURRENT_TIMESTAMP")
            .HasColumnName("created_at");
        entity.Property(e => e.ImpressionsAll)
            .HasDefaultValueSql("'0'::bigint")
            .HasColumnName("impressions_all");
        entity.Property(e => e.ImpressionsLastRun)
            .HasDefaultValueSql("'0'::bigint")
            .HasColumnName("impressions_last_run");
        entity.Property(e => e.Name)
            .HasMaxLength(512)
            .HasColumnName("name");
        entity.Property(e => e.TargetId).HasColumnName("target_id");
        entity.Property(e => e.TargetType).HasColumnName("target_type");
        entity.Property(e => e.UpdatedAt)
            .HasDefaultValueSql("CURRENT_TIMESTAMP")
            .HasColumnName("updated_at");
    }
}
