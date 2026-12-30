using Aisaka.DataAccess.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Aisaka.DataAccess.Configurations;

public class UserAvatarConfiguration : IEntityTypeConfiguration<UserAvatar>
{
    public void Configure(EntityTypeBuilder<UserAvatar> entity)
    {
        entity
            .HasNoKey()
            .ToTable("user_avatar");

        entity.HasIndex(e => e.UserId, "user_avatar_user_id_index");

        entity.HasIndex(e => e.UserId, "user_avatar_user_id_unique").IsUnique();

        entity.Property(e => e.AvatarType)
            .HasDefaultValue(1)
            .HasColumnName("avatar_type");
        entity.Property(e => e.HeadColorId).HasColumnName("head_color_id");
        entity.Property(e => e.HeadshotThumbnailUrl)
            .HasMaxLength(255)
            .HasDefaultValueSql("NULL::character varying")
            .HasColumnName("headshot_thumbnail_url");
        entity.Property(e => e.LeftArmColorId).HasColumnName("left_arm_color_id");
        entity.Property(e => e.LeftLegColorId).HasColumnName("left_leg_color_id");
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
        entity.Property(e => e.Thumbnail3dUrl)
            .HasMaxLength(255)
            .HasColumnName("thumbnail_3d_url");
        entity.Property(e => e.ThumbnailUrl)
            .HasMaxLength(255)
            .HasColumnName("thumbnail_url");
        entity.Property(e => e.TorsoColorId).HasColumnName("torso_color_id");
        entity.Property(e => e.UserId).HasColumnName("user_id");
    }
}
