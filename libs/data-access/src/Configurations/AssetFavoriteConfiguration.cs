using Aisaka.DataAccess.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Aisaka.DataAccess.Configurations;

public class AssetFavoriteConfiguration : IEntityTypeConfiguration<AssetFavorite>
{
    public void Configure(EntityTypeBuilder<AssetFavorite> entity)
    {
        entity.HasKey(e => e.Id).HasName("asset_favorite_pkey");

        entity.ToTable("asset_favorite");

        entity.HasIndex(e => e.AssetId, "asset_favorite_asset_id_index");

        entity.HasIndex(e => new { e.UserId, e.AssetId }, "asset_favorite_user_id_asset_id_unique").IsUnique();

        entity.HasIndex(e => e.UserId, "asset_favorite_user_id_index");

        entity.Property(e => e.Id).HasColumnName("id");
        entity.Property(e => e.AssetId).HasColumnName("asset_id");
        entity.Property(e => e.CreatedAt)
            .HasDefaultValueSql("CURRENT_TIMESTAMP")
            .HasColumnName("created_at");
        entity.Property(e => e.UpdatedAt)
            .HasDefaultValueSql("CURRENT_TIMESTAMP")
            .HasColumnName("updated_at");
        entity.Property(e => e.UserId).HasColumnName("user_id");
    }
}
