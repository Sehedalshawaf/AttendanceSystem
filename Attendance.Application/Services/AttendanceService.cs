
using Attendance.Application.AttendanceWindows;
using Attendance.Application.Interfaces;
using Attendance.Domain.Entities;
using Attendance.Domain.Enums;

namespace Attendance.Application.Services;

public class AttendanceService
{
    private readonly IAttendanceRecordRepository _attendanceRepository;
    private readonly AttendanceWindowService _attendanceWindowService;
    private readonly CompanyTimeZoneService _companyTimeZoneService;
    private readonly TimeProvider _timeProvider;

    public AttendanceService(
        IAttendanceRecordRepository attendanceRepository,
        AttendanceWindowService attendanceWindowService,
        CompanyTimeZoneService companyTimeZoneService,
        TimeProvider timeProvider)
    {
        _attendanceRepository = attendanceRepository;
        _attendanceWindowService = attendanceWindowService;
        _companyTimeZoneService = companyTimeZoneService;
        _timeProvider = timeProvider;
    }

    public async Task<(string? ErrorCode, AttendanceRecord? Record)>
        CheckInAsync(int employeeId)
    {
        var now = _timeProvider.GetUtcNow().UtcDateTime;

        var timeZone =
            await _companyTimeZoneService.GetCompanyTimeZoneAsync();

        var localTime = TimeZoneInfo.ConvertTimeFromUtc(
            now,
            timeZone);

        var today = DateOnly.FromDateTime(localTime);

        var window =
            await _attendanceWindowService.GetEffectiveWindowAsync(today);

        if (window == null)
            throw new InvalidOperationException(
                "Etkin attendance window bulunamadı.");

        var attendanceDate = AttendanceDayResolver.AttendanceDayOf(
            now,
            window,
            timeZone);

        

        var existingRecord =
            await _attendanceRepository
                .GetByEmployeeAndAttendanceDateAsync(
                    employeeId,
                    attendanceDate);

        if (existingRecord != null)
        {
            var difference = Math.Abs(
                (now - existingRecord.CheckInAtUtc).TotalSeconds);

            if (difference <= 60)
                return (null, existingRecord);

            return ("check-in.duplicate", existingRecord);
        }

        if (!AttendanceWindowRules.IsWithinCheckInWindow(
            TimeOnly.FromDateTime(localTime),
            window))
        {
            return ("check-in.outside-window", null);
        }

        var record = new AttendanceRecord
        {
            EmployeeId = employeeId,
            AttendanceDate = attendanceDate,
            CheckInAtUtc = now,
            CheckOutAtUtc = null,
            Source = AttendanceSource.Employee
        };

        await _attendanceRepository.AddAsync(record);
        await _attendanceRepository.SaveChangesAsync();

        return (null, record);
    }

    
public async Task<(string? ErrorCode, AttendanceRecord? Record)> CheckOutAsync(
    int employeeId)
{
    var now = _timeProvider.GetUtcNow().UtcDateTime;

    var timeZone = await _companyTimeZoneService.GetCompanyTimeZoneAsync();
    var localTime = TimeZoneInfo.ConvertTimeFromUtc(now, timeZone);
    var today = DateOnly.FromDateTime(localTime);

    var window = await _attendanceWindowService.GetEffectiveWindowAsync(today);

    if (window == null)
        throw new InvalidOperationException("Etkin attendance window bulunamadı.");

    var currentAttendanceDate =
        AttendanceDayResolver.AttendanceDayOf(now, window, timeZone);

    var previousAttendanceDate = currentAttendanceDate.AddDays(-1);

    var records = await _attendanceRepository.GetRecordsForCheckoutAsync(
        employeeId,
        currentAttendanceDate,
        previousAttendanceDate);

    var record = records
        .Where(item => item.CheckOutAtUtc == null)
        .OrderBy(item => item.AttendanceDate)
        .ThenBy(item => item.CheckInAtUtc)
        .FirstOrDefault();

    record ??= records
        .OrderByDescending(item => item.AttendanceDate)
        .ThenByDescending(item => item.CheckInAtUtc)
        .FirstOrDefault();

    if (record == null)
        return ("check-out.no-check-in", null);

    record.CheckOutAtUtc = now;

    await _attendanceRepository.SaveChangesAsync();

    return (null, record);
}



    public async Task<List<AttendanceRecord>> GetAttendanceAsync(
        int employeeId,
        DateOnly from,
        DateOnly to)
    {
        if (from > to)
            throw new ArgumentException(
                "Başlangıç tarihi bitiş tarihinden sonra olamaz.");

        return await _attendanceRepository
            .GetByEmployeeAndDateRangeAsync(
                employeeId,
                from,
                to);
    }


}
