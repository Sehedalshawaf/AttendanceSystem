
using Attendance.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Attendance.Infrastructure.Persistence.Configurations;

public class WorkDayScheduleVersionConfiguration
    : IEntityTypeConfiguration<WorkDayScheduleVersion>
{
    public void Configure(EntityTypeBuilder<WorkDayScheduleVersion> builder)
    {
        builder.ToTable("WorkDayScheduleVersions");

        builder.HasKey(v => v.Id);

        builder.Property(v => v.EffectiveFrom)
            .HasColumnType("date")
            .IsRequired();

        builder.HasIndex(v => v.EffectiveFrom)
            .IsUnique();

        builder.Property(v => v.CreatedAtUtc)
            .HasColumnType("datetime2")
            .IsRequired();

        builder.Property(v => v.CreatedByUserId)
            .IsRequired();

        builder.HasOne(v => v.CreatedByUser)
            .WithMany()
            .HasForeignKey(v => v.CreatedByUserId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasMany(v => v.Days)
            .WithOne(d => d.ScheduleVersion)
            .HasForeignKey(d => d.ScheduleVersionId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
