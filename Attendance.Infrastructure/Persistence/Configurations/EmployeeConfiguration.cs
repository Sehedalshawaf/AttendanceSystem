
using Attendance.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Attendance.Infrastructure.Persistence.Configurations;

public class EmployeeConfiguration : IEntityTypeConfiguration<Employee>
{
    public void Configure(EntityTypeBuilder<Employee> builder)
    {
        builder.ToTable("Employees");

        builder.HasKey(e => e.Id);

        builder.Property(e => e.UserId)
            .IsRequired();

        builder.Property(e => e.FirstName)
            .IsRequired();

        builder.Property(e => e.LastName)
            .IsRequired();

        builder.Property(e => e.Code)
            .IsRequired();

        builder.HasIndex(e => e.Code)
            .IsUnique();

        builder.HasIndex(e => e.UserId)
            .IsUnique();

        builder.Property(e => e.RequiredHoursPerDay)
            .HasColumnType("decimal(4,2)");

        builder.Property(e => e.AnnualVacationDays)
            .IsRequired();

        builder.Property(e => e.HireDate)
            .IsRequired();

        builder.Property(e => e.IsActive)
            .HasDefaultValue(true);

        builder.Property(e => e.DeactivatedAtUtc)
            .HasColumnType("datetime2");

        builder.HasQueryFilter(e => e.IsActive);
    }
}
