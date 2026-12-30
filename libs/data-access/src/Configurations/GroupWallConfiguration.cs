using Aisaka.DataAccess.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Aisaka.DataAccess.Configurations;

public class GroupWallConfiguration : IEntityTypeConfiguration<GroupWall>
{
    public void Configure(EntityTypeBuilder<GroupWall> entity)
    {
        entity.HasKey(e => e.Id).HasName("group_wall_pkey");

        entity.ToTable("group_wall");

        entity.HasIndex(e => new { e.GroupId, e.Id }, "group_wall_id_idx").HasFilter("(is_deleted IS FALSE)");

        entity.Property(e => e.Id).HasColumnName("id");
        entity.Property(e => e.Content)
            .HasMaxLength(1024)
            .HasColumnName("content");
        entity.Property(e => e.CreatedAt)
            .HasDefaultValueSql("CURRENT_TIMESTAMP")
            .HasColumnName("created_at");
        entity.Property(e => e.GroupId).HasColumnName("group_id");
        entity.Property(e => e.IsDeleted).HasColumnName("is_deleted");
        entity.Property(e => e.UpdatedAt)
            .HasDefaultValueSql("CURRENT_TIMESTAMP")
            .HasColumnName("updated_at");
        entity.Property(e => e.UserId).HasColumnName("user_id");
    }
}
