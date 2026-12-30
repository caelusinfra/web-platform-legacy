using Aisaka.DataAccess.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Aisaka.DataAccess.Configurations;

public class AssetServerConfiguration : IEntityTypeConfiguration<AssetServer>
{
    public void Configure(EntityTypeBuilder<AssetServer> entity)
    {
        entity
            .HasKey(e => e.Id)
            .HasName("asset_server_pkey");

        entity.ToTable("asset_server");

        entity.HasIndex(e => e.AssetId, "asset_server_asset_id_index");

        entity.HasIndex(e => e.Id, "asset_server_id_index");

        entity.Property(e => e.AssetId).HasColumnName("asset_id");
        entity.Property(e => e.CreatedAt)
            .HasDefaultValueSql("CURRENT_TIMESTAMP")
            .HasColumnName("created_at");
        entity.Property(e => e.Id).HasColumnName("id");
        entity.Property(e => e.Ip)
            .HasMaxLength(255)
            .HasColumnName("ip");
        entity.Property(e => e.Port).HasColumnName("port");
        entity.Property(e => e.ServerConnection)
            .HasMaxLength(255)
            .HasColumnName("server_connection");
        entity.Property(e => e.Status).HasColumnName("status");
        entity.Property(e => e.UpdatedAt)
            .HasDefaultValueSql("CURRENT_TIMESTAMP")
            .HasColumnName("updated_at");
    }
}
