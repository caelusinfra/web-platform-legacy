using Aisaka.DataAccess.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Aisaka.DataAccess.Configurations;

public class GroupEconomyConfiguration : IEntityTypeConfiguration<GroupEconomy>
{
    public void Configure(EntityTypeBuilder<GroupEconomy> entity)
    {
        entity
            .HasNoKey()
            .ToTable("group_economy");

        entity.HasIndex(e => e.GroupId, "group_economy_group_id_unique").IsUnique();

        entity.Property(e => e.BalanceRobux).HasColumnName("balance_robux");
        entity.Property(e => e.GroupId).HasColumnName("group_id");
    }
}
