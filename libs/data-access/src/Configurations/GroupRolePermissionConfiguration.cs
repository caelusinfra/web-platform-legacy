using Aisaka.DataAccess.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Aisaka.DataAccess.Configurations;

public class GroupRolePermissionConfiguration : IEntityTypeConfiguration<GroupRolePermission>
{
    public void Configure(EntityTypeBuilder<GroupRolePermission> entity)
    {
        entity
            .HasNoKey()
            .ToTable("group_role_permission");

        entity.Property(e => e.AddGroupPlaces).HasColumnName("add_group_places");
        entity.Property(e => e.AdvertiseGroup).HasColumnName("advertise_group");
        entity.Property(e => e.ChangeRank).HasColumnName("change_rank");
        entity.Property(e => e.CreateItems).HasColumnName("create_items");
        entity.Property(e => e.DeleteFromWall).HasColumnName("delete_from_wall");
        entity.Property(e => e.GroupRoleId).HasColumnName("group_role_id");
        entity.Property(e => e.InviteMembers).HasColumnName("invite_members");
        entity.Property(e => e.ManageClan).HasColumnName("manage_clan");
        entity.Property(e => e.ManageGroupGames).HasColumnName("manage_group_games");
        entity.Property(e => e.ManageItems).HasColumnName("manage_items");
        entity.Property(e => e.ManageRelationships).HasColumnName("manage_relationships");
        entity.Property(e => e.PostToStatus).HasColumnName("post_to_status");
        entity.Property(e => e.PostToWall).HasColumnName("post_to_wall");
        entity.Property(e => e.RemoveMembers).HasColumnName("remove_members");
        entity.Property(e => e.SpendGroupFunds).HasColumnName("spend_group_funds");
        entity.Property(e => e.ViewAuditLogs).HasColumnName("view_audit_logs");
        entity.Property(e => e.ViewStatus).HasColumnName("view_status");
        entity.Property(e => e.ViewWall).HasColumnName("view_wall");
    }
}
