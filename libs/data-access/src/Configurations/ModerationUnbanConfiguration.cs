using Aisaka.DataAccess.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Aisaka.DataAccess.Configurations;

public class ModerationUnbanConfiguration : IEntityTypeConfiguration<ModerationUnban>
{
    public void Configure(EntityTypeBuilder<ModerationUnban> entity)
    {
        entity.HasKey(e => e.Id).HasName("moderation_unban_pkey");

        entity.ToTable("moderation_unban");

        entity.Property(e => e.Id).HasColumnName("id");
        entity.Property(e => e.ActorId).HasColumnName("actor_id");
        entity.Property(e => e.CreatedAt)
            .HasDefaultValueSql("CURRENT_TIMESTAMP")
            .HasColumnName("created_at");
        entity.Property(e => e.UserId).HasColumnName("user_id");
    }
}
