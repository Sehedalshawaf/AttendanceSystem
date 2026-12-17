
using Attendance.Application.Interfaces;
using Attendance.Domain.Entities;
using Attendance.Domain.Enums;
using Attendance.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Attendance.Api.Data;

public static class DevelopmentSeed
{
    public static async Task InitializeAsync(
        AttendanceDbContext db,
        IPasswordHasher passwordHasher,
        TimeProvider timeProvider)
    {
        var now = timeProvider.GetUtcNow().UtcDateTime;
        const string adminEmail = "admin@attendancesystem.local";
        const string adminPassword = "Admin123!";

        var admin = await db.Users
            .SingleOrDefaultAsync(x => x.Email == adminEmail);

        if (admin == null)
        {
            admin = new User
            {
                Email = adminEmail,
                PasswordHash = passwordHasher.Hash(adminPassword),
                Role = UserRole.Admin,
                IsActive = true,
                CreatedAtUtc = now,
                UpdatedAtUtc = now
            };

            db.Users.Add(admin);
            await db.SaveChangesAsync();
        }
        else
{
    if (admin.Role != UserRole.Admin || !admin.IsActive)
    {
        throw new InvalidOperationException(
            "Development seed admin hesabı mevcut ancak Admin rolünde veya aktif değil.");
    }

    if (!passwordHasher.Verify(admin.PasswordHash, adminPassword))
    {
        admin.PasswordHash = passwordHasher.Hash(adminPassword);
        admin.UpdatedAtUtc = now;

        await db.SaveChangesAsync();
    }
}

        var scheduleDate = new DateOnly(2026, 1, 1);

        var scheduleExists = await db.WorkDayScheduleVersions
            .AnyAsync(x => x.EffectiveFrom == scheduleDate);

        if (!scheduleExists)
        {
            var schedule = new WorkDayScheduleVersion
            {
                EffectiveFrom = scheduleDate,
                CreatedByUserId = admin.Id,
                CreatedAtUtc = now,
                Days = Enumerable.Range(0, 7)
                    .Select(day => new WorkDayScheduleDay
                    {
                        DayOfWeek = (byte)day,
                        IsWorkDay = day >= 1 && day <= 5
                    })
                    .ToList()
            };

            db.WorkDayScheduleVersions.Add(schedule);
        }

        var windowDate = new DateOnly(2026, 1, 1);

        var windowExists = await db.AttendanceWindowVersions
            .AnyAsync(x => x.EffectiveFrom == windowDate);

        if (!windowExists)
        {
            var window = new AttendanceWindowVersion
            {
                EffectiveFrom = windowDate,
                DayAnchorLocalTime = new TimeOnly(0, 0),
                CheckInOpensLocalTime = new TimeOnly(8, 0),
                CheckInClosesLocalTime = new TimeOnly(8, 50),
                StartLocalTime = new TimeOnly(9, 0),
                EndLocalTime = new TimeOnly(17, 0),
                GraceMinutes = 10
            };

            db.AttendanceWindowVersions.Add(window);
        }

        await db.SaveChangesAsync();
    }
}
