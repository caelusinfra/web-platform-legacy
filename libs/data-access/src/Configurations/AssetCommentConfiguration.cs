using Aisaka.DataAccess.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Aisaka.DataAccess.Configurations;

public class AssetCommentConfiguration : IEntityTypeConfiguration<AssetComment>
{
    public void Configure(EntityTypeBuilder<AssetComment> entity)
    {
        entity.HasKey(e => e.Id).HasName("asset_comment_pkey");

        entity.ToTable("asset_comment");

        entity.HasIndex(e => new { e.AssetId, e.Id }, "asset_comment_asset_id_id_index");

        entity.HasIndex(e => e.UserId, "asset_comment_user_id_index");

        entity.Property(e => e.Id).HasColumnName("id");
        entity.Property(e => e.AssetId).HasColumnName("asset_id");
        entity.Property(e => e.Comment)
            .HasMaxLength(1024)
            .HasColumnName("comment");
        entity.Property(e => e.CreatedAt)
            .HasDefaultValueSql("CURRENT_TIMESTAMP")
            .HasColumnName("created_at");
        entity.Property(e => e.UpdatedAt)
            .HasDefaultValueSql("CURRENT_TIMESTAMP")
            .HasColumnName("updated_at");
        entity.Property(e => e.UserId).HasColumnName("user_id");
    }
}
