using Aisaka.DataAccess.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Aisaka.DataAccess.Configurations;

public class ModerationBadUsernameConfiguration : IEntityTypeConfiguration<ModerationBadUsername>
{
    public void Configure(EntityTypeBuilder<ModerationBadUsername> entity)
    {
        entity.HasKey(e => e.Id).HasName("moderation_bad_username_pkey");

        entity.ToTable("moderation_bad_username");

        entity.HasIndex(e => e.Username, "moderation_bad_username_username_index");

        entity.Property(e => e.Id).HasColumnName("id");
        entity.Property(e => e.Username)
            .HasMaxLength(512)
            .HasColumnName("username");
    }
}
