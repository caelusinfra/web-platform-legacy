using Aisaka.DataAccess.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Aisaka.DataAccess.Configurations;

public class UserFollowingConfiguration : IEntityTypeConfiguration<UserFollowing>
{
    public void Configure(EntityTypeBuilder<UserFollowing> entity)
    {
        entity.HasKey(e => e.Id).HasName("user_following_pkey");

        entity.ToTable("user_following");

        entity.HasIndex(e => e.UserIdBeingFollowed, "user_following_user_id_being_followed_index");

        entity.HasIndex(e => e.UserIdWhoIsFollowing, "user_following_user_id_who_is_following_index");

        entity.Property(e => e.Id).HasColumnName("id");
        entity.Property(e => e.CreatedAt)
            .HasDefaultValueSql("CURRENT_TIMESTAMP")
            .HasColumnName("created_at");
        entity.Property(e => e.UpdatedAt)
            .HasDefaultValueSql("CURRENT_TIMESTAMP")
            .HasColumnName("updated_at");
        entity.Property(e => e.UserIdBeingFollowed).HasColumnName("user_id_being_followed");
        entity.Property(e => e.UserIdWhoIsFollowing).HasColumnName("user_id_who_is_following");
    }
}
