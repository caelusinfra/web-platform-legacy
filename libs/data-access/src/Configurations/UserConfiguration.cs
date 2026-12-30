using Aisaka.DataAccess.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Aisaka.DataAccess.Configurations;

public class UserConfiguration : IEntityTypeConfiguration<User>
{
    public void Configure(EntityTypeBuilder<User> entity)
    {
        entity.HasKey(e => e.Id).HasName("user_pkey");

        entity.ToTable("user");

        entity.HasIndex(e => e.Id, "user_id_index");

        entity.HasIndex(e => e.Username, "user_username_unique").IsUnique();

        entity.HasIndex(e => new { e.Status, e.OnlineAt }, "user_status_online_at_index")
            .IsCreatedConcurrently();

        entity.Property(e => e.Id).HasColumnName("id");
        entity.Property(e => e.CreatedAt)
            .HasDefaultValueSql("CURRENT_TIMESTAMP")
            .HasColumnName("created_at");
        entity.Property(e => e.Description)
            .HasMaxLength(1024)
            .HasDefaultValueSql("NULL::character varying")
            .HasColumnName("description");
        entity.Property(e => e.DisplayName)
            .HasMaxLength(20)
            .HasColumnName("display_name");
        entity.Property(e => e.OnlineAt)
            .HasDefaultValueSql("CURRENT_TIMESTAMP")
            .HasColumnName("online_at");
        entity.Property(e => e.Password)
            .HasMaxLength(255)
            .HasColumnName("password");
        entity.Property(e => e.SessionExpiredAt).HasColumnName("session_expired_at");
        entity.Property(e => e.Status)
            .HasDefaultValue(1)
            .HasColumnName("status");
        entity.Property(e => e.Username)
            .HasMaxLength(64)
            .HasColumnName("username");
    }
}
