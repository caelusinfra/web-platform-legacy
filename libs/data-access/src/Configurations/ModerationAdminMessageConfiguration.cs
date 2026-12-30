using Aisaka.DataAccess.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Aisaka.DataAccess.Configurations;

public class ModerationAdminMessageConfiguration : IEntityTypeConfiguration<ModerationAdminMessage>
{
    public void Configure(EntityTypeBuilder<ModerationAdminMessage> entity)
    {
        entity.HasKey(e => e.Id).HasName("moderation_admin_message_pkey");

        entity.ToTable("moderation_admin_message");

        entity.Property(e => e.Id).HasColumnName("id");
        entity.Property(e => e.ActorId).HasColumnName("actor_id");
        entity.Property(e => e.Body)
            .HasMaxLength(4096)
            .HasColumnName("body");
        entity.Property(e => e.CreatedAt)
            .HasDefaultValueSql("CURRENT_TIMESTAMP")
            .HasColumnName("created_at");
        entity.Property(e => e.Subject)
            .HasMaxLength(1024)
            .HasColumnName("subject");
        entity.Property(e => e.UserId).HasColumnName("user_id");
    }
}
