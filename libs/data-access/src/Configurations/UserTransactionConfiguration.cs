using Aisaka.DataAccess.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Aisaka.DataAccess.Configurations;

public class UserTransactionConfiguration : IEntityTypeConfiguration<UserTransaction>
{
    public void Configure(EntityTypeBuilder<UserTransaction> entity)
    {
        entity.HasKey(e => e.Id).HasName("user_transaction_pkey");

        entity.ToTable("user_transaction");

        entity.HasIndex(e => e.UserAssetId, "trx_user_asset_id_idx").HasFilter("(user_asset_id IS NOT NULL)");

        entity.HasIndex(e => e.AssetId, "user_transaction_asset_type_sub_id").HasFilter("((type = 1) AND (sub_type = 1))");

        entity.HasIndex(e => e.UserIdOne, "user_transaction_user_id_one_index");

        entity.HasIndex(e => e.UserIdTwo, "user_transaction_user_id_two_index");

        entity.Property(e => e.Id).HasColumnName("id");
        entity.Property(e => e.Amount).HasColumnName("amount");
        entity.Property(e => e.AssetId).HasColumnName("asset_id");
        entity.Property(e => e.CreatedAt)
            .HasDefaultValueSql("CURRENT_TIMESTAMP")
            .HasColumnName("created_at");
        entity.Property(e => e.CurrencyType).HasColumnName("currency_type");
        entity.Property(e => e.GroupIdOne).HasColumnName("group_id_one");
        entity.Property(e => e.GroupIdTwo).HasColumnName("group_id_two");
        entity.Property(e => e.NewUsername)
            .HasMaxLength(255)
            .HasDefaultValueSql("NULL::character varying")
            .HasColumnName("new_username");
        entity.Property(e => e.OldUsername)
            .HasMaxLength(255)
            .HasDefaultValueSql("NULL::character varying")
            .HasColumnName("old_username");
        entity.Property(e => e.SubType).HasColumnName("sub_type");
        entity.Property(e => e.Type).HasColumnName("type");
        entity.Property(e => e.UserAssetId).HasColumnName("user_asset_id");
        entity.Property(e => e.UserIdOne).HasColumnName("user_id_one");
        entity.Property(e => e.UserIdTwo).HasColumnName("user_id_two");
    }
}
