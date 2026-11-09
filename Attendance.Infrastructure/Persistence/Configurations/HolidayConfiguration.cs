using Attendance.Domain.Entities;
using Attendance.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Attendance.Infrastructure.Persistence.Configurations;

public class HolidayConfiguration : IEntityTypeConfiguration<Holiday>
{
    public void Configure(EntityTypeBuilder<Holiday> builder)
    {
        builder.ToTable("Holidays");

        builder.HasKey(h => h.Id);

        builder.Property(h => h.Date)
            .HasColumnType("date")
            .IsRequired();

        builder.HasIndex(h => h.Date)
            .IsUnique();

        builder.Property(h => h.Name)
            .HasMaxLength(120)
            .IsRequired();

        builder.Property(h => h.IsHalfDay)
            .HasDefaultValue(false);

        builder.Property(h => h.Source)
            .HasDefaultValue(HolidaySource.Manual);

        builder.Property(h => h.CreatedByUserId)
            .IsRequired();

        builder.HasOne(h => h.CreatedByUser)
            .WithMany()
            .HasForeignKey(h => h.CreatedByUserId);
    }
}