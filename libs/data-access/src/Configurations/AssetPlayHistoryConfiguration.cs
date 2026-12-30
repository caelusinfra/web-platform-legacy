using Aisaka.DataAccess.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Aisaka.DataAccess.Configurations;

public class AssetPlayHistoryConfiguration : IEntityTypeConfiguration<AssetPlayHistory>
{
    public void Configure(EntityTypeBuilder<AssetPlayHistory> entity)
    {
        entity.HasKey(e => e.Id).HasName("asset_play_history_pkey");

        entity.ToTable("asset_play_history");

        entity.Property(e => e.Id).HasColumnName("id");
        entity.Property(e => e.AssetId).HasColumnName("asset_id");
        entity.Property(e => e.CreatedAt)
            .HasDefaultValueSql("CURRENT_TIMESTAMP")
            .HasColumnName("created_at");
        entity.Property(e => e.EndedAt).HasColumnName("ended_at");
        entity.Property(e => e.UserId).HasColumnName("user_id");
    }
}
