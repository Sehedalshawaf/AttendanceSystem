
using Attendance.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Attendance.Infrastructure.Persistence.Configurations;

public class WorkDayScheduleDayConfiguration
    : IEntityTypeConfiguration<WorkDayScheduleDay>
{
    public void Configure(EntityTypeBuilder<WorkDayScheduleDay> builder)
    {
        builder.ToTable("WorkDayScheduleDays");

        builder.HasKey(d => new
        {
            d.ScheduleVersionId,
            d.DayOfWeek
        });

        builder.Property(d => d.DayOfWeek)
            .IsRequired();

        builder.Property(d => d.IsWorkDay)
            .IsRequired();
    }
}
