using Attendance.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Attendance.Infrastructure.Persistence.Configurations;

public class LeaveBalanceAuditConfiguration
    : IEntityTypeConfiguration<LeaveBalanceAudit>
{
    public void Configure(EntityTypeBuilder<LeaveBalanceAudit> builder)
    {
        builder.ToTable("LeaveBalanceAudits");

        builder.HasKey(l => l.Id);

        builder.Property(l => l.Reason)
            .HasMaxLength(500)
            .IsRequired();

        builder.Property(l => l.ChangedAtUtc)
            .HasColumnType("datetime2")
            .IsRequired();

        builder.Property(l => l.DeltaBefore)
            .IsRequired();

        builder.Property(l => l.DeltaAfter)
            .IsRequired();

        builder.HasOne<Employee>()
            .WithMany()
            .HasForeignKey(l => l.EmployeeId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<User>()
            .WithMany()
            .HasForeignKey(l => l.ChangedByUserId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}