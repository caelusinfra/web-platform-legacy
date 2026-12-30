using Aisaka.DataAccess.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Aisaka.DataAccess.Configurations;

public class UniverseConfiguration : IEntityTypeConfiguration<Universe>
{
    public void Configure(EntityTypeBuilder<Universe> entity)
    {
        entity.HasKey(e => e.Id).HasName("universe_pkey");

        entity.ToTable("universe");

        entity.Property(e => e.Id).HasColumnName("id");
        entity.Property(e => e.CreatedAt)
            .HasDefaultValueSql("CURRENT_TIMESTAMP")
            .HasColumnName("created_at");
        entity.Property(e => e.CreatorId).HasColumnName("creator_id");
        entity.Property(e => e.CreatorType).HasColumnName("creator_type");
        entity.Property(e => e.GameAvatarType)
            .HasDefaultValue(3)
            .HasComment("1 -> MorphToR6, 2 -> MorphToR6, 3 -> PlayerChoice")
            .HasColumnName("game_avatar_type");
        entity.Property(e => e.IsPublic).HasColumnName("is_public");
        entity.Property(e => e.RootAssetId).HasColumnName("root_asset_id");
        entity.Property(e => e.UpdatedAt)
            .HasDefaultValueSql("CURRENT_TIMESTAMP")
            .HasColumnName("updated_at");
    }
}
