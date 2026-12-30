using Aisaka.DataAccess.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Aisaka.DataAccess.Configurations;

public class ModerationBanConfiguration : IEntityTypeConfiguration<ModerationBan>
{
    public void Configure(EntityTypeBuilder<ModerationBan> entity)
    {
        entity.HasKey(e => e.Id).HasName("moderation_ban_pkey");

        entity.ToTable("moderation_ban");

        entity.Property(e => e.Id).HasColumnName("id");
        entity.Property(e => e.ActorId).HasColumnName("actor_id");
        entity.Property(e => e.CreatedAt)
            .HasDefaultValueSql("CURRENT_TIMESTAMP")
            .HasColumnName("created_at");
        entity.Property(e => e.ExpiredAt).HasColumnName("expired_at");
        entity.Property(e => e.InternalReason)
            .HasMaxLength(1024)
            .HasColumnName("internal_reason");
        entity.Property(e => e.Reason)
            .HasMaxLength(1024)
            .HasColumnName("reason");
        entity.Property(e => e.UserId).HasColumnName("user_id");
    }
}
