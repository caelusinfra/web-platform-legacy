using Aisaka.DataAccess.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Aisaka.DataAccess.Configurations;

public class AssetServerPlayerConfiguration : IEntityTypeConfiguration<AssetServerPlayer>
{
    public void Configure(EntityTypeBuilder<AssetServerPlayer> entity)
    {
        entity
            .HasNoKey()
            .ToTable("asset_server_player");

        entity.HasIndex(e => e.AssetId, "asset_server_player_asset_id_index");

        entity.HasIndex(e => e.ServerId, "asset_server_player_server_id_index");

        entity.HasIndex(e => e.UserId, "asset_server_player_user_id_index");

        entity.HasOne<AssetServer>()
            .WithMany()
            .HasForeignKey(e => e.ServerId)
            .HasPrincipalKey(e => e.Id)
            .OnDelete(DeleteBehavior.Cascade)
            .HasConstraintName("asset_server_player_server_id_fkey");

        entity.Property(e => e.AssetId).HasColumnName("asset_id");
        entity.Property(e => e.ServerId).HasColumnName("server_id");
        entity.Property(e => e.UserId).HasColumnName("user_id");
    }
}
