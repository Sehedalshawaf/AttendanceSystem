using Attendance.Domain.Entities;
namespace Attendance.Application.AttendanceWindows;

public static class AttendanceWindowRules
{
    private const int MinutesPerDay = 24 * 60;

    public static bool IsValid(
        TimeOnly dayAnchorLocalTime,
        TimeOnly checkInOpensLocalTime,
        TimeOnly checkInClosesLocalTime,
        TimeOnly startLocalTime,
        TimeOnly endLocalTime,
        int graceMinutes)
    {
        if (graceMinutes < 0)
            return false;

        if (checkInOpensLocalTime == checkInClosesLocalTime ||
            checkInClosesLocalTime == startLocalTime)
            return false;

        var anchor = Minutes(dayAnchorLocalTime);

        var opens = SinceAnchor(checkInOpensLocalTime, anchor);

        var closes = UnwrapAfter(
            SinceAnchor(checkInClosesLocalTime, anchor),
            opens,
            allowEqual: false);

        var start = UnwrapAfter(
            SinceAnchor(startLocalTime, anchor),
            closes,
            allowEqual: false);

        var end = UnwrapAfter(
            SinceAnchor(endLocalTime, anchor),
            start,
            allowEqual: true);

        return opens < closes && closes < start && start <= end;
    }

    public static bool IsWithinCheckInWindow(
    TimeOnly currentLocalTime,
    AttendanceWindowVersion window)
{
    var anchor = Minutes(window.DayAnchorLocalTime);

    var opens = SinceAnchor(
        window.CheckInOpensLocalTime,
        anchor);

    var closes = UnwrapAfter(
        SinceAnchor(window.CheckInClosesLocalTime, anchor),
        opens,
        allowEqual: false);

    var current = SinceAnchor(currentLocalTime, anchor);

    if (current < opens)
        current += MinutesPerDay;

    return current >= opens && current <= closes;
}

    private static int SinceAnchor(TimeOnly time, int anchorMinutes)
    {
        return (Minutes(time) - anchorMinutes + MinutesPerDay)
            % MinutesPerDay;
    }

    private static int UnwrapAfter(
        int value,
        int previous,
        bool allowEqual)
    {
        while (allowEqual ? value < previous : value <= previous)
        {
            value += MinutesPerDay;
        }

        return value;
    }

    private static int Minutes(TimeOnly time)
    {
        return time.Hour * 60 + time.Minute;
    }
}
