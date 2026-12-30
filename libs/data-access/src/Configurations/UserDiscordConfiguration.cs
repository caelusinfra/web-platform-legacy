using Aisaka.DataAccess.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Aisaka.DataAccess.Configurations;

public class UserDiscordConfiguration : IEntityTypeConfiguration<UserDiscord>
{
    public void Configure(EntityTypeBuilder<UserDiscord> entity)
    {
        entity
            .HasNoKey()
            .ToTable("user_discord");

        entity.HasIndex(e => e.UserId, "user_discord_unique").IsUnique();

        entity.HasIndex(e => e.DiscordId, "user_discord_unique_1").IsUnique();

        entity.Property(e => e.CreatedAt)
            .HasDefaultValueSql("CURRENT_TIMESTAMP")
            .HasColumnType("timestamp without time zone")
            .HasColumnName("created_at");
        entity.Property(e => e.DiscordId).HasColumnName("discord_id");
        entity.Property(e => e.Id)
            .ValueGeneratedOnAdd()
            .HasColumnName("id");
        entity.Property(e => e.UpdatedAt)
            .HasDefaultValueSql("CURRENT_TIMESTAMP")
            .HasColumnType("timestamp without time zone")
            .HasColumnName("updated_at");
        entity.Property(e => e.UserId).HasColumnName("user_id");
    }
}
