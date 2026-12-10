
using Attendance.Domain.Entities;

namespace Attendance.Application.Reports;

public enum DayType
{
    WorkDay,
    NonWorkDay,
    Holiday,
    HalfDayHoliday
}

public enum DayStatus
{
    Present,
    Late,
    Absent,
    OnLeave,
    Holiday,
    NonWorkDay,
    MissingCheckOut
}

public sealed record DailyContext(
    DateOnly Date,
    AttendanceRecord? AttendanceRecord,
    WorkDayScheduleVersion WorkScheduleVersion,
    AttendanceWindowVersion AttendanceWindowVersion,
    bool IsHoliday,
    bool IsHalfDayHoliday,
    bool IsCoveredByApprovedLeave,
    decimal RequiredHoursPerDay,
    decimal UnpaidBreakThresholdHours,
    int UnpaidBreakMinutes);

public sealed record DailyResult(
    DayType DayType,
    TimeOnly? CheckInLocal,
    TimeOnly? CheckOutLocal,
    decimal WorkedHours,
    decimal RequiredHours,
    int LateMinutes,
    int EarlyLeaveMinutes,
    decimal Overtime,
    DayStatus DayStatus);

public sealed class AttendanceCalculator
{
    private readonly TimeZoneInfo _companyTimeZone;

    public AttendanceCalculator(TimeZoneInfo companyTimeZone)
    {
        _companyTimeZone = companyTimeZone;
    }

    public DailyResult Calculate(DailyContext context)
    {
        var isWorkDay = context.WorkScheduleVersion.Days
            .FirstOrDefault(day =>
                day.DayOfWeek == (byte)context.Date.DayOfWeek)
            ?.IsWorkDay == true;

        var isFullHoliday =
            context.IsHoliday && !context.IsHalfDayHoliday;

        var isHalfDayHolidayOnWorkDay =
            context.IsHoliday &&
            context.IsHalfDayHoliday &&
            isWorkDay;

        var dayType = ResolveDayType(
            isWorkDay,
            isFullHoliday,
            isHalfDayHolidayOnWorkDay);

        var record = context.AttendanceRecord;

        DateTime? checkInLocalDateTime = record is null
            ? null
            : ToLocalDateTime(record.CheckInAtUtc);

        DateTime? checkOutLocalDateTime =
            record?.CheckOutAtUtc is DateTime checkOut
                ? ToLocalDateTime(checkOut)
                : null;

        TimeOnly? checkInLocal = checkInLocalDateTime.HasValue
            ? TimeOnly.FromDateTime(checkInLocalDateTime.Value)
            : null;

        TimeOnly? checkOutLocal = checkOutLocalDateTime.HasValue
            ? TimeOnly.FromDateTime(checkOutLocalDateTime.Value)
            : null;

        var workedHours = CalculateWorkedHours(
            record,
            context.UnpaidBreakThresholdHours,
            context.UnpaidBreakMinutes);

        var requiredHours = CalculateRequiredHours(
            dayType,
            context.RequiredHoursPerDay);

        var checkInPosition = StampPosition(
            checkInLocalDateTime,
            context.Date,
            context.AttendanceWindowVersion);

        var checkOutPosition = StampPosition(
            checkOutLocalDateTime,
            context.Date,
            context.AttendanceWindowVersion);

        var lateMinutes = CalculateLateMinutes(
            checkInPosition,
            context.AttendanceWindowVersion);

        var earlyLeaveMinutes = CalculateEarlyLeaveMinutes(
            checkOutPosition,
            context.AttendanceWindowVersion);

        var overtime = CalculateOvertime(
            dayType,
            workedHours,
            context.RequiredHoursPerDay);

        var dayStatus = ResolveDayStatus(
    dayType,
    context.IsHoliday,
    record,
    context.IsCoveredByApprovedLeave,
    lateMinutes);

        return new DailyResult(
            dayType,
            checkInLocal,
            checkOutLocal,
            workedHours,
            requiredHours,
            lateMinutes,
            earlyLeaveMinutes,
            overtime,
            dayStatus);
    }

    private DateTime ToLocalDateTime(DateTime utc)
    {
        var normalizedUtc = DateTime.SpecifyKind(
            utc,
            DateTimeKind.Utc);

        return TimeZoneInfo.ConvertTimeFromUtc(
            normalizedUtc,
            _companyTimeZone);
    }

    private static DayType ResolveDayType(
        bool isWorkDay,
        bool isFullHoliday,
        bool isHalfDayHolidayOnWorkDay)
    {
        if (isFullHoliday)
            return DayType.Holiday;

        if (!isWorkDay)
            return DayType.NonWorkDay;

        return isHalfDayHolidayOnWorkDay
            ? DayType.HalfDayHoliday
            : DayType.WorkDay;
    }

    private static decimal CalculateWorkedHours(
        AttendanceRecord? record,
        decimal breakThresholdHours,
        int breakMinutes)
    {
        if (record?.CheckOutAtUtc is not DateTime checkOut)
            return 0m;

        var spanHours = (decimal)(
            checkOut - record.CheckInAtUtc).TotalHours;

        var unpaidBreakHours = spanHours > breakThresholdHours
            ? breakMinutes / 60m
            : 0m;

        return spanHours - unpaidBreakHours;
    }

    private static decimal CalculateRequiredHours(
        DayType dayType,
        decimal requiredHoursPerDay)
    {
        return dayType switch
        {
            DayType.NonWorkDay => 0m,
            DayType.Holiday => 0m,
            DayType.HalfDayHoliday => requiredHoursPerDay / 2m,
            _ => requiredHoursPerDay
        };
    }

    private static int CalculateLateMinutes(
        int? checkInPosition,
        AttendanceWindowVersion window)
    {
        if (!checkInPosition.HasValue)
            return 0;

        var opens = SinceAnchor(
            window.CheckInOpensLocalTime, window);

        var closes = UnwrapAfter(
            SinceAnchor(window.CheckInClosesLocalTime, window),
            opens);

        var expected = UnwrapAfter(
            SinceAnchor(window.StartLocalTime, window),
            closes) + window.GraceMinutes;

        return Math.Max(
            0,
            checkInPosition.Value - expected);
    }

    private static int CalculateEarlyLeaveMinutes(
        int? checkOutPosition,
        AttendanceWindowVersion window)
    {
        if (!checkOutPosition.HasValue)
            return 0;

        var opens = SinceAnchor(
            window.CheckInOpensLocalTime, window);

        var closes = UnwrapAfter(
            SinceAnchor(window.CheckInClosesLocalTime, window),
            opens);

        var start = UnwrapAfter(
            SinceAnchor(window.StartLocalTime, window),
            closes);

        var expected = UnwrapAfter(
            SinceAnchor(window.EndLocalTime, window),
            start,
            true);

        return Math.Max(
            0,
            expected - checkOutPosition.Value);
    }

    private static int? StampPosition(
        DateTime? local,
        DateOnly attendanceDate,
        AttendanceWindowVersion window)
    {
        if (!local.HasValue)
            return null;

        var localDate = DateOnly.FromDateTime(local.Value);

        var dayOffset =
            localDate.DayNumber - attendanceDate.DayNumber;

        return dayOffset * 24 * 60
            + local.Value.Hour * 60
            + local.Value.Minute
            - (window.DayAnchorLocalTime.Hour * 60
               + window.DayAnchorLocalTime.Minute);
    }

    private static int SinceAnchor(
        TimeOnly time,
        AttendanceWindowVersion window)
    {
        var minutes = time.Hour * 60 + time.Minute;

        var anchor =
            window.DayAnchorLocalTime.Hour * 60
            + window.DayAnchorLocalTime.Minute;

        return (minutes - anchor + 1440) % 1440;
    }

    private static int UnwrapAfter(
        int value,
        int boundary,
        bool allowEqual = false)
    {
        while (allowEqual ? value < boundary : value <= boundary)
            value += 1440;

        return value;
    }

    private static decimal CalculateOvertime(
        DayType dayType,
        decimal workedHours,
        decimal requiredHoursPerDay)
    {
        return dayType switch
        {
            DayType.Holiday => workedHours,
            DayType.NonWorkDay => workedHours,
            DayType.HalfDayHoliday =>
                Math.Max(0m, workedHours - requiredHoursPerDay / 2m),
            _ => Math.Max(0m, workedHours - requiredHoursPerDay)
        };
    }

    private static DayStatus ResolveDayStatus(
    DayType dayType,
    bool isHoliday,
    AttendanceRecord? record,
    bool isCoveredByApprovedLeave,
    int lateMinutes)
{
    if (isHoliday)
        return DayStatus.Holiday;

    if (dayType == DayType.NonWorkDay)
        return DayStatus.NonWorkDay;

    if (isCoveredByApprovedLeave)
        return DayStatus.OnLeave;

    if (record is null)
        return DayStatus.Absent;

    if (record.CheckOutAtUtc is null)
        return DayStatus.MissingCheckOut;

    if (lateMinutes > 0)
        return DayStatus.Late;

    return DayStatus.Present;
}
}
