using Aisaka.DataAccess.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Aisaka.DataAccess.Configurations;

public class UserMessageConfiguration : IEntityTypeConfiguration<UserMessage>
{
    public void Configure(EntityTypeBuilder<UserMessage> entity)
    {
        entity.HasKey(e => e.Id).HasName("user_message_pkey");

        entity.ToTable("user_message");

        entity.HasIndex(e => e.UserIdFrom, "user_message_user_id_from_index");

        entity.HasIndex(e => e.UserIdTo, "user_message_user_id_to_index");

        entity.Property(e => e.Id).HasColumnName("id");
        entity.Property(e => e.Body)
            .HasMaxLength(8192)
            .HasColumnName("body");
        entity.Property(e => e.CreatedAt)
            .HasDefaultValueSql("CURRENT_TIMESTAMP")
            .HasColumnName("created_at");
        entity.Property(e => e.IsArchived).HasColumnName("is_archived");
        entity.Property(e => e.IsRead).HasColumnName("is_read");
        entity.Property(e => e.Subject)
            .HasMaxLength(255)
            .HasColumnName("subject");
        entity.Property(e => e.UpdatedAt)
            .HasDefaultValueSql("CURRENT_TIMESTAMP")
            .HasColumnName("updated_at");
        entity.Property(e => e.UserIdFrom).HasColumnName("user_id_from");
        entity.Property(e => e.UserIdTo).HasColumnName("user_id_to");
    }
}
