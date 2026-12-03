
using Attendance.Application.AttendanceWindows;
using Xunit;

namespace Attendance.Tests.Unit;

public class AttendanceWindowTests
{
    [Fact]
    public void Validation_AcceptsValidSameDayWindow()
    {
        var result = AttendanceWindowRules.IsValid(
            new TimeOnly(0, 0),
            new TimeOnly(8, 0),
            new TimeOnly(9, 0),
            new TimeOnly(9, 30),
            new TimeOnly(17, 30),
            10);

        Assert.True(result);
    }

    [Fact]
    public void Validation_AcceptsWraparoundWindow()
    {
        var result = AttendanceWindowRules.IsValid(
            new TimeOnly(4, 0),
            new TimeOnly(20, 0),
            new TimeOnly(6, 0),
            new TimeOnly(7, 0),
            new TimeOnly(8, 0),
            10);

        Assert.True(result);
    }

    [Fact]
    public void Validation_RejectsNegativeGraceMinutes()
    {
        var result = AttendanceWindowRules.IsValid(
            new TimeOnly(0, 0),
            new TimeOnly(8, 0),
            new TimeOnly(9, 0),
            new TimeOnly(9, 30),
            new TimeOnly(17, 30),
            -1);

        Assert.False(result);
    }

    
[Fact]
public void Validation_RejectsEqualOpenAndCloseTimes()
{
    var result = AttendanceWindowRules.IsValid(
        new TimeOnly(0, 0),
        new TimeOnly(10, 0),
        new TimeOnly(10, 0),
        new TimeOnly(11, 0),
        new TimeOnly(17, 30),
        10);

    Assert.False(result);
}


    [Fact]
    public void AttendanceDay_UsesCalendarDate_WhenAnchorIsMidnight()
    {
        var window = new Attendance.Domain.Entities.AttendanceWindowVersion
        {
            DayAnchorLocalTime = new TimeOnly(0, 0)
        };

        var result = AttendanceDayResolver.AttendanceDayOf(
            new DateTime(2026, 12, 1, 6, 0, 0, DateTimeKind.Utc),
            window,
            TimeZoneInfo.Utc);

        Assert.Equal(new DateOnly(2026, 12, 1), result);
    }

    [Fact]
    public void AttendanceDay_BeforeAnchor_BelongsToPreviousDay()
    {
        var window = new Attendance.Domain.Entities.AttendanceWindowVersion
        {
            DayAnchorLocalTime = new TimeOnly(4, 0)
        };

        var result = AttendanceDayResolver.AttendanceDayOf(
            new DateTime(2026, 12, 1, 3, 59, 0, DateTimeKind.Utc),
            window,
            TimeZoneInfo.Utc);

        Assert.Equal(new DateOnly(2026, 11, 30), result);
    }

    [Fact]
    public void AttendanceDay_AtAnchor_BelongsToCurrentDay()
    {
        var window = new Attendance.Domain.Entities.AttendanceWindowVersion
        {
            DayAnchorLocalTime = new TimeOnly(4, 0)
        };

        var result = AttendanceDayResolver.AttendanceDayOf(
            new DateTime(2026, 12, 1, 4, 0, 0, DateTimeKind.Utc),
            window,
            TimeZoneInfo.Utc);

        Assert.Equal(new DateOnly(2026, 12, 1), result);
    }

    [Fact]
    public void AttendanceDay_AfterAnchor_BelongsToCurrentDay()
    {
        var window = new Attendance.Domain.Entities.AttendanceWindowVersion
        {
            DayAnchorLocalTime = new TimeOnly(4, 0)
        };

        var result = AttendanceDayResolver.AttendanceDayOf(
            new DateTime(2026, 12, 1, 6, 0, 0, DateTimeKind.Utc),
            window,
            TimeZoneInfo.Utc);

        Assert.Equal(new DateOnly(2026, 12, 1), result);
    }

}
