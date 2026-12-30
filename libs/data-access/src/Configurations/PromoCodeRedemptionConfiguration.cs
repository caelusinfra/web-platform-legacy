using Aisaka.DataAccess.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Aisaka.DataAccess.Configurations;

public class PromoCodeRedemptionConfiguration : IEntityTypeConfiguration<PromoCodeRedemption>
{
    public void Configure(EntityTypeBuilder<PromoCodeRedemption> entity)
    {
        entity
            .HasKey(e => e.Id);

        entity.ToTable("promo_code_redemptions");


        entity.Property(e => e.Id).HasColumnName("id");
        entity.Property(e => e.PromoCodeID).HasColumnName("promo_code_id");
        entity.Property(e => e.UserID).HasColumnName("user_id");
        entity.Property(e => e.CreatedAt).HasColumnName("created_at");
        entity.Property(e => e.UpdatedAt).HasColumnName("updated_at");

        entity.HasIndex(e => new { e.PromoCodeID, e.UserID }, "promo_code_redemptions_promo_code_id_user_id_key")
            .IsUnique();
    }
}
