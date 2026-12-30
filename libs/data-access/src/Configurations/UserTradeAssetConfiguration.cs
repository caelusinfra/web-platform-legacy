using Aisaka.DataAccess.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Aisaka.DataAccess.Configurations;

public class UserTradeAssetConfiguration : IEntityTypeConfiguration<UserTradeAsset>
{
    public void Configure(EntityTypeBuilder<UserTradeAsset> entity)
    {
        entity
            .HasNoKey()
            .ToTable("user_trade_asset");

        entity.HasIndex(e => e.TradeId, "user_trade_asset_trade_id_index");

        entity.Property(e => e.TradeId).HasColumnName("trade_id");
        entity.Property(e => e.UserAssetId).HasColumnName("user_asset_id");
        entity.Property(e => e.UserId).HasColumnName("user_id");
    }
}
