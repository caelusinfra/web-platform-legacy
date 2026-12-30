using Aisaka.DataAccess.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Aisaka.DataAccess.Configurations;

public class UserBanConfiguration : IEntityTypeConfiguration<UserBan>
{
    public void Configure(EntityTypeBuilder<UserBan> entity)
    {
        entity.HasKey(e => e.Id).HasName("user_ban_pkey");

        entity.ToTable("user_ban");

        entity.HasIndex(e => e.AuthorUserId, "user_ban_author_user_id_index");

        entity.HasIndex(e => e.UserId, "user_ban_user_id_index");

        entity.Property(e => e.Id).HasColumnName("id");
        entity.Property(e => e.AuthorUserId).HasColumnName("author_user_id");
        entity.Property(e => e.CreatedAt)
            .HasDefaultValueSql("CURRENT_TIMESTAMP")
            .HasColumnName("created_at");
        entity.Property(e => e.ExpiredAt).HasColumnName("expired_at");
        entity.Property(e => e.InternalReason)
            .HasMaxLength(4096)
            .HasDefaultValueSql("NULL::character varying")
            .HasColumnName("internal_reason");
        entity.Property(e => e.Reason)
            .HasMaxLength(255)
            .HasColumnName("reason");
        entity.Property(e => e.UpdatedAt)
            .HasDefaultValueSql("CURRENT_TIMESTAMP")
            .HasColumnName("updated_at");
        entity.Property(e => e.UserId).HasColumnName("user_id");
    }
}
