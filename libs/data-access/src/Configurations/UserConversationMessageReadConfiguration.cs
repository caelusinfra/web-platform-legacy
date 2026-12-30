using Aisaka.DataAccess.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Aisaka.DataAccess.Configurations;

public class UserConversationMessageReadConfiguration : IEntityTypeConfiguration<UserConversationMessageRead>
{
    public void Configure(EntityTypeBuilder<UserConversationMessageRead> entity)
    {
        entity
            .HasNoKey()
            .ToTable("user_conversation_message_read");

        entity.HasIndex(e => new { e.ConversationId, e.UserId }, "user_conversation_message_read_conversation_id_user_id_unique").IsUnique();

        entity.Property(e => e.ConversationId).HasColumnName("conversation_id");
        entity.Property(e => e.CreatedAt)
            .HasDefaultValueSql("CURRENT_TIMESTAMP")
            .HasColumnName("created_at");
        entity.Property(e => e.UpdatedAt)
            .HasDefaultValueSql("CURRENT_TIMESTAMP")
            .HasColumnName("updated_at");
        entity.Property(e => e.UserId).HasColumnName("user_id");
    }
}
