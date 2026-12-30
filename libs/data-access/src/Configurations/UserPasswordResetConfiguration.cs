using Aisaka.DataAccess.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Aisaka.DataAccess.Configurations;

public class UserPasswordResetConfiguration : IEntityTypeConfiguration<UserPasswordReset>
{
    public void Configure(EntityTypeBuilder<UserPasswordReset> entity)
    {
        entity.HasKey(e => e.Id).HasName("user_password_reset_pkey");

        entity.ToTable("user_password_reset");

        entity.Property(e => e.Id)
            .HasMaxLength(64)
            .HasColumnName("id");
        entity.Property(e => e.CreatedAt)
            .HasDefaultValueSql("CURRENT_TIMESTAMP")
            .HasColumnName("created_at");
        entity.Property(e => e.SocialUrl)
            .HasMaxLength(1024)
            .HasColumnName("social_url");
        entity.Property(e => e.Status).HasColumnName("status");
        entity.Property(e => e.UserId).HasColumnName("user_id");
        entity.Property(e => e.VerificationPhrase)
            .HasMaxLength(1024)
            .HasColumnName("verification_phrase");
    }
}
