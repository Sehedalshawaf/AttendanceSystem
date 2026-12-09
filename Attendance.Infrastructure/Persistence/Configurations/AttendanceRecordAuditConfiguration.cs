using Attendance.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Attendance.Infrastructure.Persistence.Configurations;

public class AttendanceRecordAuditConfiguration
    : IEntityTypeConfiguration<AttendanceRecordAudit>
{
    public void Configure(EntityTypeBuilder<AttendanceRecordAudit> builder)
    {
        builder.ToTable("AttendanceRecordAudits");

        builder.HasKey(audit => audit.Id);

        builder.Property(audit => audit.ChangedAtUtc)
            .HasColumnType("datetime2")
            .IsRequired();

        builder.Property(audit => audit.OldJson);

        builder.Property(audit => audit.NewJson)
            .IsRequired();

        builder.HasOne(audit => audit.Record)
            .WithMany()
            .HasForeignKey(audit => audit.RecordId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(audit => audit.ChangedByUser)
            .WithMany()
            .HasForeignKey(audit => audit.ChangedByUserId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(audit => audit.RecordId);
        builder.HasIndex(audit => audit.ChangedByUserId);
    }
}
