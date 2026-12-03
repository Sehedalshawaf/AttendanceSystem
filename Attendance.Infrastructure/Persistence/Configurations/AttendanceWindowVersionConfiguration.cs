using Attendance.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Attendance.Infrastructure.Persistence.Configurations;

public class AttendanceWindowVersionConfiguration
    : IEntityTypeConfiguration<AttendanceWindowVersion>
{
    public void Configure(EntityTypeBuilder<AttendanceWindowVersion> builder)
    {
        builder.ToTable("AttendanceWindowVersions");

        builder.HasKey(v => v.Id);

        builder.Property(v => v.EffectiveFrom)
            .HasColumnType("date")
            .IsRequired();

        builder.HasIndex(v => v.EffectiveFrom)
            .IsUnique();

        builder.Property(v => v.DayAnchorLocalTime)
            .HasDefaultValue(TimeOnly.MinValue)
            .IsRequired();

        builder.Property(v => v.StartLocalTime)
            .IsRequired();

        builder.Property(v => v.EndLocalTime)
            .IsRequired();

        builder.Property(v => v.CheckInOpensLocalTime)
            .IsRequired();

        builder.Property(v => v.CheckInClosesLocalTime)
            .IsRequired();

        builder.Property(v => v.GraceMinutes)
            .IsRequired();
    }
}
