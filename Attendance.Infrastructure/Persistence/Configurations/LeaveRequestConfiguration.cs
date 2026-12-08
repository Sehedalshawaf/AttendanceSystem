using Attendance.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Attendance.Infrastructure.Persistence.Configurations;

public class LeaveRequestConfiguration : IEntityTypeConfiguration<LeaveRequest>
{
    public void Configure(EntityTypeBuilder<LeaveRequest> builder)
    {
        builder.ToTable("LeaveRequests");

        builder.HasKey(l => l.Id);

        builder.Property(l => l.StartDate)
            .HasColumnType("date")
            .IsRequired();

        builder.Property(l => l.EndDate)
            .HasColumnType("date")
            .IsRequired();

        builder.Property(l => l.Type)
            .IsRequired();

        builder.Property(l => l.Status)
            .IsRequired();

        builder.Property(l => l.Reason)
            .HasMaxLength(500);

        builder.Property(l => l.DecidedAtUtc)
            .HasColumnType("datetime2");

        builder.Property(l => l.CreatedAtUtc)
            .HasColumnType("datetime2")
            .IsRequired();

        builder.HasOne(l => l.Employee)
            .WithMany()
            .HasForeignKey(l => l.EmployeeId);

        builder.HasOne<User>()
            .WithMany()
            .HasForeignKey(l => l.DecidedByUserId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}