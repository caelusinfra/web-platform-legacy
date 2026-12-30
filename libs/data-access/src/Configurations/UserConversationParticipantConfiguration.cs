using Aisaka.DataAccess.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Aisaka.DataAccess.Configurations;

public class UserConversationParticipantConfiguration : IEntityTypeConfiguration<UserConversationParticipant>
{
    public void Configure(EntityTypeBuilder<UserConversationParticipant> entity)
    {
        entity
            .HasNoKey()
            .ToTable("user_conversation_participant");

        entity.HasIndex(e => e.ConversationId, "user_conversation_participant_conversation_id_index");

        entity.HasIndex(e => new { e.ConversationId, e.UserId }, "user_conversation_participant_conversation_id_user_id_unique").IsUnique();

        entity.HasIndex(e => e.UserId, "user_conversation_participant_user_id_index");

        entity.Property(e => e.ConversationId).HasColumnName("conversation_id");
        entity.Property(e => e.CreatedAt)
            .HasDefaultValueSql("CURRENT_TIMESTAMP")
            .HasColumnName("created_at");
        entity.Property(e => e.UserId).HasColumnName("user_id");
    }
}
