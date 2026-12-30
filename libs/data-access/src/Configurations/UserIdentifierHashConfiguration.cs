using Aisaka.DataAccess.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Aisaka.DataAccess.Configurations;

public class UserIdentifierHashConfiguration : IEntityTypeConfiguration<UserIdentifierHash>
{
    public void Configure(EntityTypeBuilder<UserIdentifierHash> entity)
    {
        entity.HasKey(e => e.Id).HasName("user_identifier_hash_pkey");

        entity.ToTable("user_identifier_hash");

        entity.HasIndex(e => new { e.IdentifierType, e.LastSeen }, "ix_user_identifier_hash_last_seen");

        entity.HasIndex(e => new { e.IdentifierType, e.Hash }, "ix_user_identifier_hash_lookup");

        entity.HasIndex(e => new { e.UserId, e.IdentifierType, e.Hash }, "user_identifier_hash_user_id_identifier_type_hash_key").IsUnique();

        entity.Property(e => e.Id).HasColumnName("id");
        entity.Property(e => e.FirstSeen)
            .HasDefaultValueSql("now()")
            .HasColumnName("first_seen");
        entity.Property(e => e.Hash).HasColumnName("hash");
        entity.Property(e => e.HitCount)
            .HasDefaultValue(1L)
            .HasColumnName("hit_count");
        entity.Property(e => e.IdentifierType).HasColumnName("identifier_type");
        entity.Property(e => e.LastSeen)
            .HasDefaultValueSql("now()")
            .HasColumnName("last_seen");
        entity.Property(e => e.UserId).HasColumnName("user_id");
    }
}
