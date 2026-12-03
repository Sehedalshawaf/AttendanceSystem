
using Attendance.Domain.Entities;

namespace Attendance.Application.AttendanceWindows;

public static class AttendanceDayResolver
{
    public static DateOnly AttendanceDayOf(
        DateTime utc,
        AttendanceWindowVersion window,
        TimeZoneInfo timeZone)
    {
        var utcValue = DateTime.SpecifyKind(utc, DateTimeKind.Utc);

        var local = TimeZoneInfo.ConvertTimeFromUtc(
            utcValue,
            timeZone);

        var localDate = DateOnly.FromDateTime(local);
        var localTime = TimeOnly.FromDateTime(local);

        return localTime >= window.DayAnchorLocalTime
            ? localDate
            : localDate.AddDays(-1);
    }
}
