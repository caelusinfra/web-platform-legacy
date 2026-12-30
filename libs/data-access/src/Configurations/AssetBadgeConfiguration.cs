using Aisaka.DataAccess.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Aisaka.DataAccess.Configurations;

public class AssetBadgeConfiguration : IEntityTypeConfiguration<AssetBadge>
{
    public void Configure(EntityTypeBuilder<AssetBadge> entity)
    {
        entity
            .HasNoKey()
            .ToTable("asset_badge");

        entity.Property(e => e.AssetId).HasColumnName("asset_id");
        entity.Property(e => e.Enabled).HasColumnName("enabled");
        entity.Property(e => e.UniverseId).HasColumnName("universe_id");
    }
}
