using Aisaka.DataAccess.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Aisaka.DataAccess.Configurations;

public class ModerationSetAlertConfiguration : IEntityTypeConfiguration<ModerationSetAlert>
{
    public void Configure(EntityTypeBuilder<ModerationSetAlert> entity)
    {
        entity.HasKey(e => e.Id).HasName("moderation_set_alert_pkey");

        entity.ToTable("moderation_set_alert");

        entity.Property(e => e.Id).HasColumnName("id");
        entity.Property(e => e.ActorId).HasColumnName("actor_id");
        entity.Property(e => e.Alert)
            .HasMaxLength(4096)
            .HasDefaultValueSql("NULL::character varying")
            .HasColumnName("alert");
        entity.Property(e => e.AlertUrl)
            .HasMaxLength(4096)
            .HasDefaultValueSql("NULL::character varying")
            .HasColumnName("alert_url");
        entity.Property(e => e.CreatedAt)
            .HasDefaultValueSql("CURRENT_TIMESTAMP")
            .HasColumnName("created_at");
    }
}
