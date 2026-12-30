using Aisaka.DataAccess.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Aisaka.DataAccess.Configurations;

public class UserPreviousUsernameConfiguration : IEntityTypeConfiguration<UserPreviousUsername>
{
    public void Configure(EntityTypeBuilder<UserPreviousUsername> entity)
    {
        entity.HasKey(e => e.Id).HasName("user_previous_username_pkey");

        entity.ToTable("user_previous_username");

        entity.HasIndex(e => e.UserId, "user_previous_username_user_id_index");

        entity.HasIndex(e => e.Username, "user_previous_username_username_index");

        entity.Property(e => e.Id).HasColumnName("id");
        entity.Property(e => e.CreatedAt)
            .HasDefaultValueSql("CURRENT_TIMESTAMP")
            .HasColumnName("created_at");
        entity.Property(e => e.UpdatedAt)
            .HasDefaultValueSql("CURRENT_TIMESTAMP")
            .HasColumnName("updated_at");
        entity.Property(e => e.UserId).HasColumnName("user_id");
        entity.Property(e => e.Username)
            .HasMaxLength(255)
            .HasColumnName("username");
    }
}
