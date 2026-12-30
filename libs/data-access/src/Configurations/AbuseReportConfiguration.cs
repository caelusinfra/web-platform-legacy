using Aisaka.DataAccess.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Aisaka.DataAccess.Configurations;

public class AbuseReportConfiguration : IEntityTypeConfiguration<AbuseReport>
{
    public void Configure(EntityTypeBuilder<AbuseReport> entity)
    {
        entity
            .HasNoKey()
            .ToTable("abuse_report");

        entity.HasIndex(e => e.Id, "abuse_report_id_unique").IsUnique();

        entity.Property(e => e.AuthorId).HasColumnName("author_id");
        entity.Property(e => e.CreatedAt)
            .HasDefaultValueSql("CURRENT_TIMESTAMP")
            .HasColumnName("created_at");
        entity.Property(e => e.Id)
            .HasMaxLength(128)
            .HasColumnName("id");
        entity.Property(e => e.ReportMessage)
            .HasMaxLength(1024)
            .HasColumnName("report_message");
        entity.Property(e => e.ReportReason).HasColumnName("report_reason");
        entity.Property(e => e.ReportStatus).HasColumnName("report_status");
        entity.Property(e => e.UpdatedAt)
            .HasDefaultValueSql("CURRENT_TIMESTAMP")
            .HasColumnName("updated_at");
        entity.Property(e => e.UserId).HasColumnName("user_id");
    }
}
