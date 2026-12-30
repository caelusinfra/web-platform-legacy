using Aisaka.DataAccess.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Aisaka.DataAccess.Configurations;

public class UserTradeConfiguration : IEntityTypeConfiguration<UserTrade>
{
    public void Configure(EntityTypeBuilder<UserTrade> entity)
    {
        entity.HasKey(e => e.Id).HasName("user_trade_pkey");

        entity.ToTable("user_trade");

        entity.HasIndex(e => e.UserIdOne, "user_trade_user_id_one_index");

        entity.HasIndex(e => e.UserIdTwo, "user_trade_user_id_two_index");

        entity.Property(e => e.Id).HasColumnName("id");
        entity.Property(e => e.CreatedAt)
            .HasDefaultValueSql("CURRENT_TIMESTAMP")
            .HasColumnName("created_at");
        entity.Property(e => e.ExpiresAt).HasColumnName("expires_at");
        entity.Property(e => e.Status).HasColumnName("status");
        entity.Property(e => e.UpdatedAt)
            .HasDefaultValueSql("CURRENT_TIMESTAMP")
            .HasColumnName("updated_at");
        entity.Property(e => e.UserIdOne).HasColumnName("user_id_one");
        entity.Property(e => e.UserIdOneRobux).HasColumnName("user_id_one_robux");
        entity.Property(e => e.UserIdTwo).HasColumnName("user_id_two");
        entity.Property(e => e.UserIdTwoRobux).HasColumnName("user_id_two_robux");
    }
}
