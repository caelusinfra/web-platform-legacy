using Aisaka.DataAccess.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Aisaka.DataAccess.Configurations;

public class UserConversationConfiguration : IEntityTypeConfiguration<UserConversation>
{
    public void Configure(EntityTypeBuilder<UserConversation> entity)
    {
        entity.HasKey(e => e.Id).HasName("user_conversation_pkey");

        entity.ToTable("user_conversation");

        entity.Property(e => e.Id).HasColumnName("id");
        entity.Property(e => e.ConversationType).HasColumnName("conversation_type");
        entity.Property(e => e.CreatedAt)
            .HasDefaultValueSql("CURRENT_TIMESTAMP")
            .HasColumnName("created_at");
        entity.Property(e => e.CreatorId).HasColumnName("creator_id");
        entity.Property(e => e.Title)
            .HasMaxLength(255)
            .HasDefaultValueSql("NULL::character varying")
            .HasColumnName("title");
    }
}
