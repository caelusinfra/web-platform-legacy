using Aisaka.DataAccess.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Aisaka.DataAccess.Configurations;

public class UserSettingConfiguration : IEntityTypeConfiguration<UserSetting>
{
    public void Configure(EntityTypeBuilder<UserSetting> entity)
    {
        entity
            .HasNoKey()
            .ToTable("user_settings");

        entity.HasIndex(e => e.UserId, "user_settings_user_id_index");

        entity.HasIndex(e => e.UserId, "user_settings_user_id_unique").IsUnique();

        entity.Property(e => e.Gender)
            .HasDefaultValue(3)
            .HasColumnName("gender");
        entity.Property(e => e.InventoryPrivacy)
            .HasDefaultValue(1)
            .HasColumnName("inventory_privacy");
        entity.Property(e => e.PrivateMessagePrivacy)
            .HasDefaultValue(1)
            .HasColumnName("private_message_privacy");
        entity.Property(e => e.Theme)
            .HasDefaultValue(1)
            .HasColumnName("theme");
        entity.Property(e => e.TradeFilter)
            .HasDefaultValue(1)
            .HasColumnName("trade_filter");
        entity.Property(e => e.TradePrivacy)
            .HasDefaultValue(1)
            .HasColumnName("trade_privacy");
        entity.Property(e => e.UserId).HasColumnName("user_id");
    }
}
