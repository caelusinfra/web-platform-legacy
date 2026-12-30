using Aisaka.DataAccess.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Aisaka.DataAccess.Configurations;

public class WebSettingConfiguration : IEntityTypeConfiguration<WebSetting>
{
    public void Configure(EntityTypeBuilder<WebSetting> entity)
    {
        entity
            .HasKey(e => e.Id);

        entity.ToTable("web_settings");

        entity.HasIndex(e => e.GroupName, "web_settings_group_name_index");

        entity.HasIndex(e => e.Name, "web_settings_name_index");

        entity.Property(e => e.Id).HasColumnName("id");
        entity.Property(e => e.GroupName).HasColumnName("group_name");
        entity.Property(e => e.Name).HasColumnName("name");
        entity.Property(e => e.Type).HasColumnName("type");
        entity.Property(e => e.Value).HasColumnName("value");
        entity.Property(e => e.Comment).HasColumnName("comment");
        entity.Property(e => e.CreatedAt).HasColumnName("created_at");
        entity.Property(e => e.LastModified).HasColumnName("last_modified");
    }
}
