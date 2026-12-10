
using Attendance.Application.Reports;
using Attendance.Domain.Entities;
using Xunit;

namespace Attendance.Tests.Unit;

public class AttendanceCalculatorTests
{
    private static readonly TimeZoneInfo TestTimeZone =
        TimeZoneInfo.Utc;

    private static readonly DateOnly TestDate =
        new(2026, 12, 7); // Monday

    private static AttendanceCalculator CreateCalculator()
    {
        return new AttendanceCalculator(TestTimeZone);
    }

    private static WorkDayScheduleVersion CreateSchedule(
        bool isWorkDay = true)
    {
        var schedule = new WorkDayScheduleVersion
        {
            EffectiveFrom = TestDate
        };

        for (byte day = 0; day < 7; day++)
        {
            schedule.Days.Add(new WorkDayScheduleDay
            {
                DayOfWeek = day,
                IsWorkDay = isWorkDay
            });
        }

        return schedule;
    }

    private static AttendanceWindowVersion CreateWindow(
        TimeOnly? anchor = null)
    {
        return new AttendanceWindowVersion
        {
            EffectiveFrom = TestDate,
            DayAnchorLocalTime = anchor ?? new TimeOnly(0, 0),
            CheckInOpensLocalTime = new TimeOnly(7, 0),
            CheckInClosesLocalTime = new TimeOnly(8, 59),
            StartLocalTime = new TimeOnly(9, 0),
            EndLocalTime = new TimeOnly(17, 0),
            GraceMinutes = 10
        };
    }

    private static AttendanceRecord CreateRecord(
        DateTime checkIn,
        DateTime? checkOut)
    {
        return new AttendanceRecord
        {
            AttendanceDate = TestDate,
            CheckInAtUtc = DateTime.SpecifyKind(
                checkIn, DateTimeKind.Utc),
            CheckOutAtUtc = checkOut.HasValue
                ? DateTime.SpecifyKind(
                    checkOut.Value, DateTimeKind.Utc)
                : null
        };
    }

    private static DailyContext CreateContext(
        AttendanceRecord? record = null,
        bool isWorkDay = true,
        bool isHoliday = false,
        bool isHalfDayHoliday = false,
        bool isOnLeave = false,
        decimal requiredHours = 8m,
        decimal breakThreshold = 6m,
        int breakMinutes = 60,
        TimeOnly? anchor = null)
    {
        return new DailyContext(
            TestDate,
            record,
            CreateSchedule(isWorkDay),
            CreateWindow(anchor),
            isHoliday,
            isHalfDayHoliday,
            isOnLeave,
            requiredHours,
            breakThreshold,
            breakMinutes);
    }

    [Theory]
    [InlineData(6, 0, 6)]
    [InlineData(6, 1, 5.016666666666667)]
    [InlineData(7, 0, 6)]
    [InlineData(8, 0, 7)]
    public void Calculate_WorkedHours_AppliesBreakRule(
        int hours,
        int minutes,
        decimal expected)
    {
        var record = CreateRecord(
            new DateTime(2026, 12, 7, 9, 0, 0),
            new DateTime(2026, 12, 7, 9, 0, 0)
                .AddHours(hours)
                .AddMinutes(minutes));

        var result = CreateCalculator().Calculate(
            CreateContext(record));

        Assert.Equal(expected, result.WorkedHours);
    }

    [Fact]
    public void Calculate_WorkedHours_IsZeroWhenRecordIsMissing()
    {
        var result = CreateCalculator().Calculate(
            CreateContext());

        Assert.Equal(0m, result.WorkedHours);
    }

    [Fact]
    public void Calculate_WorkedHours_IsZeroWhenCheckOutIsMissing()
    {
        var record = CreateRecord(
            new DateTime(2026, 12, 7, 9, 0, 0),
            null);

        var result = CreateCalculator().Calculate(
            CreateContext(record));

        Assert.Equal(0m, result.WorkedHours);
    }

    [Theory]
    [InlineData(true, false, false, "WorkDay", 8)]
    [InlineData(false, false, false, "NonWorkDay", 0)]
    [InlineData(true, true, false, "Holiday", 0)]
    [InlineData(true, true, true, "HalfDayHoliday", 4)]
    [InlineData(false, true, true, "NonWorkDay", 0)]
    public void Calculate_ResolvesDayTypeAndRequiredHours(
        bool isWorkDay,
        bool isHoliday,
        bool isHalfDayHoliday,
        string expectedDayType,
        decimal expectedHours)
    {
        var result = CreateCalculator().Calculate(
            CreateContext(
                isWorkDay: isWorkDay,
                isHoliday: isHoliday,
                isHalfDayHoliday: isHalfDayHoliday));

        Assert.Equal(
            Enum.Parse<DayType>(expectedDayType),
            result.DayType);

        Assert.Equal(expectedHours, result.RequiredHours);
    }

    [Theory]
    [InlineData(true, false, false, 10, 1)]
    [InlineData(true, true, true, 5, 1)]
    [InlineData(true, true, false, 8, 7)]
    [InlineData(false, false, false, 8, 7)]
    [InlineData(true, false, false, 7, 0)]
    public void Calculate_Overtime_AppliesDayTypeRules(
        bool isWorkDay,
        bool isHoliday,
        bool isHalfDayHoliday,
        int workedHours,
        decimal expectedOvertime)
    {
        var record = CreateRecord(
            new DateTime(2026, 12, 7, 9, 0, 0),
            new DateTime(2026, 12, 7, 9, 0, 0)
                .AddHours(workedHours));

        var result = CreateCalculator().Calculate(
            CreateContext(
                record,
                isWorkDay,
                isHoliday,
                isHalfDayHoliday));

        Assert.Equal(expectedOvertime, result.Overtime);
    }

    [Theory]
    [InlineData(9, 10, 0)]
    [InlineData(9, 11, 1)]
    [InlineData(9, 20, 10)]
    [InlineData(8, 59, 0)]
    public void Calculate_LateMinutes_RespectsGracePeriod(
        int checkInHour,
        int checkInMinute,
        int expectedLateMinutes)
    {
        var record = CreateRecord(
            new DateTime(
                2026, 12, 7,
                checkInHour,
                checkInMinute,
                0),
            new DateTime(2026, 12, 7, 17, 0, 0));

        var result = CreateCalculator().Calculate(
            CreateContext(record));

        Assert.Equal(expectedLateMinutes, result.LateMinutes);
    }

    [Fact]
    public void Calculate_EarlyLeaveMinutes_ReturnsDifference()
    {
        var record = CreateRecord(
            new DateTime(2026, 12, 7, 9, 0, 0),
            new DateTime(2026, 12, 7, 16, 30, 0));

        var result = CreateCalculator().Calculate(
            CreateContext(record));

        Assert.Equal(30, result.EarlyLeaveMinutes);
    }

    [Fact]
    public void Calculate_MissingCheckIn_ReturnsZeroLateMinutes()
    {
        var result = CreateCalculator().Calculate(
            CreateContext());

        Assert.Equal(0, result.LateMinutes);
    }

    [Fact]
    public void Calculate_MissingCheckOut_ReturnsZeroEarlyLeaveMinutes()
    {
        var record = CreateRecord(
            new DateTime(2026, 12, 7, 9, 0, 0),
            null);

        var result = CreateCalculator().Calculate(
            CreateContext(record));

        Assert.Equal(0, result.EarlyLeaveMinutes);
    }

    
[Theory]
[InlineData(false, false, false, false, false, 0, "Absent")]
[InlineData(false, false, true, false, false, 0, "OnLeave")]
[InlineData(false, true, true, false, false, 0, "NonWorkDay")]
[InlineData(true, false, true, false, false, 0, "Holiday")]
[InlineData(false, false, false, true, true, 11, "MissingCheckOut")]
[InlineData(false, false, false, true, false, 11, "Late")]
[InlineData(false, false, false, true, false, 10, "Present")]
[InlineData(true, true, true, true, true, 11, "Holiday")]
[InlineData(false, true, true, true, true, 11, "NonWorkDay")]
[InlineData(false, false, true, true, true, 11, "OnLeave")]

public void Calculate_DayStatus_RespectsPrecedence(
    bool isHoliday,
    bool isNonWorkDay,
    bool isOnLeave,
    bool hasRecord,
    bool missingCheckOut,
    int checkInMinute,
    string expectedStatus)
{
    AttendanceRecord? record = null;

    if (hasRecord)
    {
        record = CreateRecord(
            new DateTime(
                2026, 12, 7, 9, checkInMinute, 0),
            missingCheckOut
                ? null
                : new DateTime(2026, 12, 7, 17, 0, 0));
    }

    var result = CreateCalculator().Calculate(
        CreateContext(
            record,
            isWorkDay: !isNonWorkDay,
            isHoliday: isHoliday,
            isOnLeave: isOnLeave));

    Assert.Equal(
        Enum.Parse<DayStatus>(expectedStatus),
        result.DayStatus);
}

[Fact]
public void Calculate_WithMidnightAnchor_UsesCalendarDay()
{
    var record = CreateRecord(
        new DateTime(2026, 12, 7, 9, 0, 0),
        new DateTime(2026, 12, 7, 17, 0, 0));

    var result = CreateCalculator().Calculate(
        CreateContext(record, anchor: new TimeOnly(0, 0)));

    Assert.Equal(new TimeOnly(9, 0), result.CheckInLocal);
    Assert.Equal(new TimeOnly(17, 0), result.CheckOutLocal);
    Assert.Equal(0, result.LateMinutes);
    Assert.Equal(0, result.EarlyLeaveMinutes);
}

[Fact]
public void Calculate_WithFourAmAnchor_HandlesOvernightShift()
{
    var record = CreateRecord(
        new DateTime(2026, 12, 7, 22, 0, 0),
        new DateTime(2026, 12, 8, 6, 0, 0));

    var window = new AttendanceWindowVersion
    {
        EffectiveFrom = TestDate,
        DayAnchorLocalTime = new TimeOnly(4, 0),
        CheckInOpensLocalTime = new TimeOnly(20, 0),
        CheckInClosesLocalTime = new TimeOnly(21, 0),
        StartLocalTime = new TimeOnly(22, 0),
        EndLocalTime = new TimeOnly(6, 0),
        GraceMinutes = 0
    };

    var context = new DailyContext(
        TestDate,
        record,
        CreateSchedule(),
        window,
        false,
        false,
        false,
        8m,
        6m,
        60);

    var result = CreateCalculator().Calculate(context);

    Assert.Equal(new TimeOnly(22, 0), result.CheckInLocal);
    Assert.Equal(new TimeOnly(6, 0), result.CheckOutLocal);
    Assert.Equal(7m, result.WorkedHours);
    Assert.Equal(0, result.LateMinutes);
    Assert.Equal(0, result.EarlyLeaveMinutes);
    Assert.Equal(DayStatus.Present, result.DayStatus);
}


[Fact]
public void Calculate_HalfDayHolidayOnNonWorkDay_RemainsNonWorkDay()
{
    var record = CreateRecord(
        new DateTime(2026, 12, 7, 9, 0, 0),
        new DateTime(2026, 12, 7, 14, 0, 0));

    var result = CreateCalculator().Calculate(
        CreateContext(
            record,
            isWorkDay: false,
            isHoliday: true,
            isHalfDayHoliday: true));

    Assert.Equal(DayType.NonWorkDay, result.DayType);
    Assert.Equal(0m, result.RequiredHours);
    Assert.Equal(5m, result.WorkedHours);
    Assert.Equal(5m, result.Overtime);
}

[Fact]
public void Calculate_ConvertsUtcTimestampsToCompanyLocalTime()
{
    var companyTimeZone =
        TimeZoneInfo.FindSystemTimeZoneById("Europe/Istanbul");

    var calculator = new AttendanceCalculator(companyTimeZone);

    var record = CreateRecord(
        new DateTime(2026, 12, 7, 6, 0, 0),
        new DateTime(2026, 12, 7, 14, 0, 0));

    var result = calculator.Calculate(CreateContext(record));

    Assert.Equal(new TimeOnly(9, 0), result.CheckInLocal);
    Assert.Equal(new TimeOnly(17, 0), result.CheckOutLocal);
}
}
