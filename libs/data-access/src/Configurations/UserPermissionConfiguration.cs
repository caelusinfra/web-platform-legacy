using Aisaka.DataAccess.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Aisaka.DataAccess.Configurations;

public class UserPermissionConfiguration : IEntityTypeConfiguration<UserPermission>
{
    public void Configure(EntityTypeBuilder<UserPermission> entity)
    {
        entity
            .HasNoKey()
            .ToTable("user_permission");

        entity.HasIndex(e => e.UserId, "user_permission_user_id_index");

        entity.HasIndex(e => new { e.UserId, e.Permission }, "user_permission_user_id_permission_unique").IsUnique();

        entity.Property(e => e.CreatedAt)
            .HasDefaultValueSql("CURRENT_TIMESTAMP")
            .HasColumnName("created_at");
        entity.Property(e => e.Permission).HasColumnName("permission");
        entity.Property(e => e.UserId).HasColumnName("user_id");
    }
}
