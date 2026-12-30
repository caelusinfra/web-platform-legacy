using Aisaka.DataAccess.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Aisaka.DataAccess.Configurations;

public class FeatureFlagConfiguration : IEntityTypeConfiguration<FeatureFlag>
{
    public void Configure(EntityTypeBuilder<FeatureFlag> entity)
    {
        entity.HasKey(e => e.Id).HasName("feature_flag_pk");

        entity.ToTable("feature_flag");

        entity.Property(e => e.Id).HasColumnName("id");
        entity.Property(e => e.Group).HasColumnName("group");
        entity.Property(e => e.Name).HasColumnName("name");
        entity.Property(e => e.Value).HasColumnName("value");
    }
}
