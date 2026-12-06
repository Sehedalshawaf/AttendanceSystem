using Attendance.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Attendance.Infrastructure.Persistence.Configurations;

public class AttendanceRecordConfiguration
    : IEntityTypeConfiguration<AttendanceRecord>
{
    public void Configure(EntityTypeBuilder<AttendanceRecord> builder)
    {
        builder.ToTable("AttendanceRecords");

        builder.HasKey(record => record.Id);

        builder.Property(record => record.AttendanceDate)
            .HasColumnType("date")
            .IsRequired();

        builder.Property(record => record.CheckInAtUtc)
            .IsRequired();

        builder.Property(record => record.CheckOutAtUtc);

        builder.Property(record => record.Source)
            .IsRequired();

        builder.HasIndex(record => new
        {
            record.EmployeeId,
            record.AttendanceDate
        })
        .IsUnique();

        builder.HasOne(record => record.Employee)
            .WithMany()
            .HasForeignKey(record => record.EmployeeId);
    }
}