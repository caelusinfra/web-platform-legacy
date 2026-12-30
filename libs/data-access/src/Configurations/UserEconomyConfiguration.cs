using Aisaka.DataAccess.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Aisaka.DataAccess.Configurations;

public class UserEconomyConfiguration : IEntityTypeConfiguration<UserEconomy>
{
    public void Configure(EntityTypeBuilder<UserEconomy> entity)
    {
        entity
            .HasNoKey()
            .ToTable("user_economy");

        entity.HasIndex(e => e.UserId, "user_economy_user_id_index");

        entity.HasIndex(e => e.UserId, "user_economy_user_id_unique").IsUnique();

        entity.Property(e => e.BalanceRobux).HasColumnName("balance_robux");
        entity.Property(e => e.UserId).HasColumnName("user_id");
    }
}
