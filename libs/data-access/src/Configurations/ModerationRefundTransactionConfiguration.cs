using Aisaka.DataAccess.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Aisaka.DataAccess.Configurations;

public class ModerationRefundTransactionConfiguration : IEntityTypeConfiguration<ModerationRefundTransaction>
{
    public void Configure(EntityTypeBuilder<ModerationRefundTransaction> entity)
    {
        entity.HasKey(e => e.Id).HasName("moderation_refund_transaction_pkey");

        entity.ToTable("moderation_refund_transaction");

        entity.Property(e => e.Id).HasColumnName("id");
        entity.Property(e => e.ActorId).HasColumnName("actor_id");
        entity.Property(e => e.Amount).HasColumnName("amount");
        entity.Property(e => e.AssetId).HasColumnName("asset_id");
        entity.Property(e => e.CreatedAt)
            .HasDefaultValueSql("CURRENT_TIMESTAMP")
            .HasColumnName("created_at");
        entity.Property(e => e.CurrencyType).HasColumnName("currency_type");
        entity.Property(e => e.TransactionId).HasColumnName("transaction_id");
        entity.Property(e => e.UserAssetId).HasColumnName("user_asset_id");
        entity.Property(e => e.UserIdOne).HasColumnName("user_id_one");
        entity.Property(e => e.UserIdTwo).HasColumnName("user_id_two");
    }
}
