using Aisaka.DataAccess.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Aisaka.DataAccess.Configurations;

public class GroupSocialLinkConfiguration : IEntityTypeConfiguration<GroupSocialLink>
{
    public void Configure(EntityTypeBuilder<GroupSocialLink> entity)
    {
        entity.HasKey(e => e.Id).HasName("group_social_link_pkey");

        entity.ToTable("group_social_link");

        entity.HasIndex(e => e.GroupId, "group_social_link_group_id_index");

        entity.Property(e => e.Id).HasColumnName("id");
        entity.Property(e => e.CreatedAt)
            .HasDefaultValueSql("CURRENT_TIMESTAMP")
            .HasColumnName("created_at");
        entity.Property(e => e.GroupId).HasColumnName("group_id");
        entity.Property(e => e.Title)
            .HasMaxLength(255)
            .HasColumnName("title");
        entity.Property(e => e.Type).HasColumnName("type");
        entity.Property(e => e.UpdatedAt)
            .HasDefaultValueSql("CURRENT_TIMESTAMP")
            .HasColumnName("updated_at");
        entity.Property(e => e.Url)
            .HasMaxLength(255)
            .HasColumnName("url");
    }
}
