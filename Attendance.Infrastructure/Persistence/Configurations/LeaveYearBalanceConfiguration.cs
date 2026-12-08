using Attendance.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Attendance.Infrastructure.Persistence.Configurations;

public class LeaveYearBalanceConfiguration
    : IEntityTypeConfiguration<LeaveYearBalance>
{
    public void Configure(EntityTypeBuilder<LeaveYearBalance> builder)
    {
        builder.ToTable("LeaveYearBalances");

        builder.HasKey(l => new { l.EmployeeId, l.Year });

        builder.Property(l => l.Year)
            .IsRequired();

        builder.Property(l => l.Entitlement)
            .IsRequired();

        builder.Property(l => l.CarriedIn)
            .IsRequired();

        builder.Property(l => l.ManualAdjustment)
            .HasDefaultValue(0)
            .IsRequired();

        builder.Property(l => l.CreatedAtUtc)
            .HasColumnType("datetime2")
            .IsRequired();

        builder.HasOne(l => l.Employee)
            .WithMany()
            .HasForeignKey(l => l.EmployeeId);
    }
}