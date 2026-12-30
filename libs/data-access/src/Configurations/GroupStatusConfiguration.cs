using Aisaka.DataAccess.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Aisaka.DataAccess.Configurations;

public class GroupStatusConfiguration : IEntityTypeConfiguration<GroupStatus>
{
    public void Configure(EntityTypeBuilder<GroupStatus> entity)
    {
        entity.HasKey(e => e.Id).HasName("group_status_pkey");

        entity.ToTable("group_status");

        entity.HasIndex(e => e.UserId, "group_status_user_id_index");

        entity.Property(e => e.Id).HasColumnName("id");
        entity.Property(e => e.CreatedAt)
            .HasDefaultValueSql("CURRENT_TIMESTAMP")
            .HasColumnName("created_at");
        entity.Property(e => e.GroupId).HasColumnName("group_id");
        entity.Property(e => e.Status)
            .HasMaxLength(255)
            .HasColumnName("status");
        entity.Property(e => e.UpdatedAt)
            .HasDefaultValueSql("CURRENT_TIMESTAMP")
            .HasColumnName("updated_at");
        entity.Property(e => e.UserId).HasColumnName("user_id");
    }
}
