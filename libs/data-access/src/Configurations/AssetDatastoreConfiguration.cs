using Aisaka.DataAccess.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Aisaka.DataAccess.Configurations;

public class AssetDatastoreConfiguration : IEntityTypeConfiguration<AssetDatastore>
{
    public void Configure(EntityTypeBuilder<AssetDatastore> entity)
    {
        entity.HasKey(e => e.Id).HasName("asset_datastore_pkey");

        entity.ToTable("asset_datastore");

        entity.HasIndex(e => new { e.AssetId, e.Scope, e.Key, e.Name }, "asset_datastore_lookup_idx")
            .IsCreatedConcurrently();

        entity.Property(e => e.Id).HasColumnName("id");
        entity.Property(e => e.AssetId).HasColumnName("asset_id");
        entity.Property(e => e.CreatedAt)
            .HasDefaultValueSql("CURRENT_TIMESTAMP")
            .HasColumnName("created_at");
        entity.Property(e => e.Key)
            .HasMaxLength(255)
            .HasColumnName("key");
        entity.Property(e => e.Name)
            .HasMaxLength(255)
            .HasColumnName("name");
        entity.Property(e => e.Scope)
            .HasMaxLength(255)
            .HasColumnName("scope");
        entity.Property(e => e.UniverseId).HasColumnName("universe_id");
        entity.Property(e => e.UpdatedAt)
            .HasDefaultValueSql("CURRENT_TIMESTAMP")
            .HasColumnName("updated_at");
        entity.Property(e => e.Value)
            .HasMaxLength(1048576)
            .HasColumnName("value");
    }
}
