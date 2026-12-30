using Aisaka.DataAccess.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Aisaka.DataAccess.Configurations;

public class ModerationBadUsernameLogConfiguration : IEntityTypeConfiguration<ModerationBadUsernameLog>
{
    public void Configure(EntityTypeBuilder<ModerationBadUsernameLog> entity)
    {
        entity.HasKey(e => e.Id).HasName("moderation_bad_username_log_pkey");

        entity.ToTable("moderation_bad_username_log");

        entity.Property(e => e.Id).HasColumnName("id");
        entity.Property(e => e.AuthorId).HasColumnName("author_id");
        entity.Property(e => e.CreatedAt)
            .HasDefaultValueSql("CURRENT_TIMESTAMP")
            .HasColumnName("created_at");
        entity.Property(e => e.UserId).HasColumnName("user_id");
        entity.Property(e => e.Username)
            .HasMaxLength(512)
            .HasColumnName("username");
    }
}
