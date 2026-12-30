using Aisaka.DataAccess.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Aisaka.DataAccess.Configurations;

public class GroupUserConfiguration : IEntityTypeConfiguration<GroupUser>
{
    public void Configure(EntityTypeBuilder<GroupUser> entity)
    {
        entity.HasKey(e => e.Id).HasName("group_user_pkey");

        entity.ToTable("group_user");

        entity.HasIndex(e => new { e.GroupRoleId, e.Id }, "group_user_group_role_id_id_index");

        entity.HasIndex(e => e.UserId, "group_user_user_id_index");

        entity.Property(e => e.Id).HasColumnName("id");
        entity.Property(e => e.GroupRoleId).HasColumnName("group_role_id");
        entity.Property(e => e.UserId).HasColumnName("user_id");
    }
}
