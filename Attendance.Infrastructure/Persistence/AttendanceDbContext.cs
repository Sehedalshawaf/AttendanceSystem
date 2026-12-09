using Attendance.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Attendance.Infrastructure.Persistence;

public class AttendanceDbContext : DbContext
{
    public AttendanceDbContext(DbContextOptions<AttendanceDbContext> options)
        : base(options)
    {
    }

    public DbSet<User> Users => Set<User>();

    public DbSet<Employee> Employees => Set<Employee>();

    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();

    public DbSet<Holiday> Holidays => Set<Holiday>();
    public DbSet<AppSetting> AppSettings => Set<AppSetting>();

    public DbSet<LeaveRequest> LeaveRequests => Set<LeaveRequest>();

    public DbSet<LeaveYearBalance> LeaveYearBalances => Set<LeaveYearBalance>();

    public DbSet<LeaveBalanceAudit> LeaveBalanceAudits => Set<LeaveBalanceAudit>();

    public DbSet<AttendanceRecord> AttendanceRecords => Set<AttendanceRecord>();

    public DbSet<AttendanceRecordAudit> AttendanceRecordAudits
        => Set<AttendanceRecordAudit>();
    public DbSet<WorkDayScheduleVersion> WorkDayScheduleVersions
    => Set<WorkDayScheduleVersion>();

public DbSet<WorkDayScheduleDay> WorkDayScheduleDays
    => Set<WorkDayScheduleDay>();

    public DbSet<AttendanceWindowVersion> AttendanceWindowVersions
    => Set<AttendanceWindowVersion>();


protected override void OnModelCreating(ModelBuilder modelBuilder)
{
    base.OnModelCreating(modelBuilder);

    modelBuilder.ApplyConfigurationsFromAssembly(
        typeof(AttendanceDbContext).Assembly);

    modelBuilder.Entity<AppSetting>().HasData(
    new AppSetting
    {
        Key = "CompanyTimeZoneId",
        Value = "Europe/Istanbul"
    },
    new AppSetting
    {
        Key = "UnpaidBreakThresholdHours",
        Value = "6"
    },
    new AppSetting
    {
        Key = "UnpaidBreakMinutes",
        Value = "60"
    },
    new AppSetting
    {
        Key = "HijriAdjustment",
        Value = "0"
    }
);
}
}