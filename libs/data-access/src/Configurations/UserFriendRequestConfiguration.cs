using Aisaka.DataAccess.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Aisaka.DataAccess.Configurations;

public class UserFriendRequestConfiguration : IEntityTypeConfiguration<UserFriendRequest>
{
    public void Configure(EntityTypeBuilder<UserFriendRequest> entity)
    {
        entity.HasKey(e => e.Id).HasName("user_friend_request_pkey");

        entity.ToTable("user_friend_request");

        entity.HasIndex(e => e.UserIdOne, "user_friend_request_user_id_one_index");

        entity.HasIndex(e => e.UserIdTwo, "user_friend_request_user_id_two_index");

        entity.Property(e => e.Id).HasColumnName("id");
        entity.Property(e => e.CreatedAt)
            .HasDefaultValueSql("CURRENT_TIMESTAMP")
            .HasColumnName("created_at");
        entity.Property(e => e.UpdatedAt)
            .HasDefaultValueSql("CURRENT_TIMESTAMP")
            .HasColumnName("updated_at");
        entity.Property(e => e.UserIdOne).HasColumnName("user_id_one");
        entity.Property(e => e.UserIdTwo).HasColumnName("user_id_two");
    }
}
