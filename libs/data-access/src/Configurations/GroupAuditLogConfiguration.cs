using Aisaka.DataAccess.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Aisaka.DataAccess.Configurations;

public class GroupAuditLogConfiguration : IEntityTypeConfiguration<GroupAuditLog>
{
    public void Configure(EntityTypeBuilder<GroupAuditLog> entity)
    {
        entity.HasKey(e => e.Id).HasName("group_audit_log_pkey");

        entity.ToTable("group_audit_log");

        entity.Property(e => e.Id).HasColumnName("id");
        entity.Property(e => e.Action).HasColumnName("action");
        entity.Property(e => e.CreatedAt)
            .HasDefaultValueSql("CURRENT_TIMESTAMP")
            .HasColumnName("created_at");
        entity.Property(e => e.CurrencyAmount).HasColumnName("currency_amount");
        entity.Property(e => e.CurrencyType).HasColumnName("currency_type");
        entity.Property(e => e.FundRecipientUserId).HasColumnName("fund_recipient_user_id");
        entity.Property(e => e.GroupId).HasColumnName("group_id");
        entity.Property(e => e.NewDescription)
            .HasMaxLength(255)
            .HasDefaultValueSql("NULL::character varying")
            .HasColumnName("new_description");
        entity.Property(e => e.NewName)
            .HasMaxLength(255)
            .HasDefaultValueSql("NULL::character varying")
            .HasColumnName("new_name");
        entity.Property(e => e.NewOwnerUserId).HasColumnName("new_owner_user_id");
        entity.Property(e => e.NewRank).HasColumnName("new_rank");
        entity.Property(e => e.NewRoleId).HasColumnName("new_role_id");
        entity.Property(e => e.OldDescription)
            .HasMaxLength(255)
            .HasDefaultValueSql("NULL::character varying")
            .HasColumnName("old_description");
        entity.Property(e => e.OldName)
            .HasMaxLength(255)
            .HasDefaultValueSql("NULL::character varying")
            .HasColumnName("old_name");
        entity.Property(e => e.OldRank).HasColumnName("old_rank");
        entity.Property(e => e.OldRoleId).HasColumnName("old_role_id");
        entity.Property(e => e.PostDesc)
            .HasMaxLength(255)
            .HasDefaultValueSql("NULL::character varying")
            .HasColumnName("post_desc");
        entity.Property(e => e.PostUserId).HasColumnName("post_user_id");
        entity.Property(e => e.RoleSetId).HasColumnName("role_set_id");
        entity.Property(e => e.UpdatedAt)
            .HasDefaultValueSql("CURRENT_TIMESTAMP")
            .HasColumnName("updated_at");
        entity.Property(e => e.UserId).HasColumnName("user_id");
        entity.Property(e => e.UserIdRangeChange).HasColumnName("user_id_range_change");
    }
}
