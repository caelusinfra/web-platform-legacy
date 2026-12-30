using Aisaka.DataAccess.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Aisaka.DataAccess.Configurations;

public class GroupRoleConfiguration : IEntityTypeConfiguration<GroupRole>
{
    public void Configure(EntityTypeBuilder<GroupRole> entity)
    {
        entity.HasKey(e => e.Id).HasName("group_role_pkey");

        entity.ToTable("group_role");

        entity.HasIndex(e => e.GroupId, "group_role_group_id_index");

        entity.Property(e => e.Id).HasColumnName("id");
        entity.Property(e => e.Description)
            .HasMaxLength(255)
            .HasColumnName("description");
        entity.Property(e => e.GroupId).HasColumnName("group_id");
        entity.Property(e => e.MemberCount)
            .HasDefaultValueSql("'0'::bigint")
            .HasColumnName("member_count");
        entity.Property(e => e.Name)
            .HasMaxLength(255)
            .HasColumnName("name");
        entity.Property(e => e.Rank).HasColumnName("rank");
    }
}
