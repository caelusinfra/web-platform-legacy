using Aisaka.DataAccess.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Aisaka.DataAccess.Configurations;

public class PromoCodeAwardConfiguration : IEntityTypeConfiguration<PromoCodeAward>
{
    public void Configure(EntityTypeBuilder<PromoCodeAward> entity)
    {
        entity
            .HasKey(e => e.Id);

        entity.ToTable("promo_code_awards");


        entity.Property(e => e.Id).HasColumnName("id");
        entity.Property(e => e.PromoCodeID).HasColumnName("promo_code_id");
        entity.Property(e => e.AwardType).HasColumnName("award_type");
        entity.Property(e => e.AwardValue).HasColumnName("award_value");
        entity.Property(e => e.CreatedAt).HasColumnName("created_at");
        entity.Property(e => e.UpdatedAt).HasColumnName("updated_at");
    }
}
