using Aisaka.DataAccess.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Aisaka.DataAccess.Configurations;

public class UserOutfitConfiguration : IEntityTypeConfiguration<UserOutfit>
{
    public void Configure(EntityTypeBuilder<UserOutfit> entity)
    {
        entity.HasKey(e => e.Id).HasName("user_outfit_pkey");

        entity.ToTable("user_outfit");

        entity.HasIndex(e => e.Id, "user_outfit_id_unique").IsUnique();

        entity.HasIndex(e => e.UserId, "user_outfit_user_id_index");

        entity.Property(e => e.Id).HasColumnName("id");
        entity.Property(e => e.AvatarType)
            .HasDefaultValue(1)
            .HasColumnName("avatar_type");
        entity.Property(e => e.CreatedAt)
            .HasDefaultValueSql("CURRENT_TIMESTAMP")
            .HasColumnName("created_at");
        entity.Property(e => e.HeadColorId).HasColumnName("head_color_id");
        entity.Property(e => e.HeadshotThumbnailUrl)
            .HasMaxLength(255)
            .HasColumnName("headshot_thumbnail_url");
        entity.Property(e => e.LeftArmColorId).HasColumnName("left_arm_color_id");
        entity.Property(e => e.LeftLegColorId).HasColumnName("left_leg_color_id");
        entity.Property(e => e.Name)
            .HasMaxLength(255)
            .HasColumnName("name");
        entity.Property(e => e.RightArmColorId).HasColumnName("right_arm_color_id");
        entity.Property(e => e.RightLegColorId).HasColumnName("right_leg_color_id");
        entity.Property(e => e.ScaleBodyType)
            .HasDefaultValueSql("'0'::double precision")
            .HasColumnName("scale_body_type");
        entity.Property(e => e.ScaleDepth)
            .HasDefaultValueSql("'1'::double precision")
            .HasColumnName("scale_depth");
        entity.Property(e => e.ScaleHead)
            .HasDefaultValueSql("'1'::double precision")
            .HasColumnName("scale_head");
        entity.Property(e => e.ScaleHeight)
            .HasDefaultValueSql("'1'::double precision")
            .HasColumnName("scale_height");
        entity.Property(e => e.ScaleProportion)
            .HasDefaultValueSql("'0'::double precision")
            .HasColumnName("scale_proportion");
        entity.Property(e => e.ScaleWidth)
            .HasDefaultValueSql("'1'::double precision")
            .HasColumnName("scale_width");
        entity.Property(e => e.ThumbnailUrl)
            .HasMaxLength(255)
            .HasColumnName("thumbnail_url");
        entity.Property(e => e.TorsoColorId).HasColumnName("torso_color_id");
        entity.Property(e => e.UserId).HasColumnName("user_id");
    }
}
