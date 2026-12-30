using Aisaka.DataAccess.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Aisaka.DataAccess.Configurations;

public class ModerationGiveItemConfiguration : IEntityTypeConfiguration<ModerationGiveItem>
{
    public void Configure(EntityTypeBuilder<ModerationGiveItem> entity)
    {
        entity.HasKey(e => e.Id).HasName("moderation_give_item_pkey");

        entity.ToTable("moderation_give_item");

        entity.Property(e => e.Id).HasColumnName("id");
        entity.Property(e => e.AuthorUserId).HasColumnName("author_user_id");
        entity.Property(e => e.CreatedAt)
            .HasDefaultValueSql("CURRENT_TIMESTAMP")
            .HasColumnName("created_at");
        entity.Property(e => e.UserAssetId).HasColumnName("user_asset_id");
        entity.Property(e => e.UserId).HasColumnName("user_id");
        entity.Property(e => e.UserIdFrom).HasColumnName("user_id_from");
    }
}
