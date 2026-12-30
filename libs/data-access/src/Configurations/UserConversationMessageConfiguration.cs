using Aisaka.DataAccess.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Aisaka.DataAccess.Configurations;

public class UserConversationMessageConfiguration : IEntityTypeConfiguration<UserConversationMessage>
{
    public void Configure(EntityTypeBuilder<UserConversationMessage> entity)
    {
        entity
            .HasNoKey()
            .ToTable("user_conversation_message");

        entity.HasIndex(e => new { e.ConversationId, e.CreatedAt }, "user_conversation_message_conversation_id_created_at_index");

        entity.HasIndex(e => e.ConversationId, "user_conversation_message_conversation_id_index");

        entity.HasIndex(e => e.Id, "user_conversation_message_id_unique").IsUnique();

        entity.Property(e => e.ConversationId).HasColumnName("conversation_id");
        entity.Property(e => e.CreatedAt)
            .HasDefaultValueSql("CURRENT_TIMESTAMP")
            .HasColumnName("created_at");
        entity.Property(e => e.Id)
            .HasMaxLength(64)
            .HasColumnName("id");
        entity.Property(e => e.Message).HasColumnName("message");
        entity.Property(e => e.UserId).HasColumnName("user_id");
    }
}
