using Aisaka.DataAccess.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Aisaka.DataAccess.Configurations;

public class AssetPermissionConfiguration : IEntityTypeConfiguration<AssetPermission>
{
    public void Configure(EntityTypeBuilder<AssetPermission> entity)
    {
        entity.HasKey(e => e.Id).HasName("asset_permission_pk");

        entity.ToTable("asset_permission");

        entity.Property(e => e.Id).HasColumnName("id");
        entity.Property(e => e.PermissionType)
            .HasDefaultValue((short)1)
            .HasComment("0 -> Play (aka when game privated)\r\n1 -> Edit")
            .HasColumnName("permission_type");
        entity.Property(e => e.UniverseId)
            .ValueGeneratedOnAdd()
            .HasColumnName("universe_id");
        entity.Property(e => e.UserId)
            .ValueGeneratedOnAdd()
            .HasColumnName("user_id");
    }
}
