using Aisaka.DataAccess.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Aisaka.DataAccess.Configurations;

public class ModerationGiveRobuxConfiguration : IEntityTypeConfiguration<ModerationGiveRobux>
{
    public void Configure(EntityTypeBuilder<ModerationGiveRobux> entity)
    {
        entity.HasKey(e => e.Id).HasName("moderation_give_robux_pkey");

        entity.ToTable("moderation_give_robux");

        entity.Property(e => e.Id).HasColumnName("id");
        entity.Property(e => e.Amount).HasColumnName("amount");
        entity.Property(e => e.AuthorUserId).HasColumnName("author_user_id");
        entity.Property(e => e.CreatedAt)
            .HasDefaultValueSql("CURRENT_TIMESTAMP")
            .HasColumnName("created_at");
        entity.Property(e => e.UserId).HasColumnName("user_id");
    }
}
