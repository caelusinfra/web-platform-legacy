using Aisaka.DataAccess.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Aisaka.DataAccess.Configurations;

public class GroupSettingConfiguration : IEntityTypeConfiguration<GroupSetting>
{
    public void Configure(EntityTypeBuilder<GroupSetting> entity)
    {
        entity
            .HasNoKey()
            .ToTable("group_settings");

        entity.HasIndex(e => e.GroupId, "group_settings_group_id_unique").IsUnique();

        entity.Property(e => e.ApprovalRequired).HasColumnName("approval_required");
        entity.Property(e => e.EnemiesAllowed).HasColumnName("enemies_allowed");
        entity.Property(e => e.FundsVisible).HasColumnName("funds_visible");
        entity.Property(e => e.GamesVisible).HasColumnName("games_visible");
        entity.Property(e => e.GroupId).HasColumnName("group_id");
    }
}
