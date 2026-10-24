
using Attendance.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Attendance.Infrastructure.Persistence.Configurations;

public class UserConfiguration : IEntityTypeConfiguration<User>
{
    public void Configure(EntityTypeBuilder<User> builder)
    {
        builder.ToTable("Users");

        builder.HasKey(u => u.Id);

        
builder.Property(u => u.Email)
    .IsRequired()
    .UseCollation("Latin1_General_100_CI_AS");


        builder.Property(u => u.PasswordHash)
            .IsRequired();

        builder.Property(u => u.Role)
            .HasConversion<string>()
            .IsRequired();

        builder.Property(u => u.IsActive)
            .HasDefaultValue(true);

        builder.Property(u => u.DeactivatedAtUtc)
            .HasColumnType("datetime2");
        
        
builder.Property(u => u.CreatedAtUtc)
    .HasColumnType("datetime2")
    .IsRequired();

builder.Property(u => u.UpdatedAtUtc)
    .HasColumnType("datetime2")
    .IsRequired();


        builder.HasIndex(u => u.Email)
            .IsUnique()
            .HasDatabaseName("IX_Users_Email");

        builder.HasOne(u => u.Employee)
            .WithOne(e => e.User)
            .HasForeignKey<Employee>(e => e.UserId);
    }
}
