using Aisaka.DataAccess.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Aisaka.DataAccess.Configurations;

public class UserAvatarAssetConfiguration : IEntityTypeConfiguration<UserAvatarAsset>
{
    public void Configure(EntityTypeBuilder<UserAvatarAsset> entity)
    {
        entity
            .HasNoKey()
            .ToTable("user_avatar_asset");

        entity.HasIndex(e => e.UserId, "user_avatar_asset_user_id_index");

        entity.Property(e => e.AssetId).HasColumnName("asset_id");
        entity.Property(e => e.UserId).HasColumnName("user_id");
    }
}
