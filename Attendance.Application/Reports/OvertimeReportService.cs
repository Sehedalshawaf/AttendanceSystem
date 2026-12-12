
using System.Globalization;
using Attendance.Application.Interfaces;
using Attendance.Application.Services;

namespace Attendance.Application.Reports;

public class OvertimeReportService
{
    private readonly IEmployeeRepository _employeeRepository;
    private readonly IAttendanceRecordRepository _attendanceRepository;
    private readonly IHolidayRepository _holidayRepository;
    private readonly ILeaveBalanceRepository _leaveRepository;
    private readonly IWorkDayScheduleRepository _workScheduleRepository;
    private readonly IAttendanceWindowRepository _attendanceWindowRepository;
    private readonly IAppSettingRepository _appSettingRepository;
    private readonly CompanyTimeZoneService _companyTimeZoneService;

    public OvertimeReportService(
        IEmployeeRepository employeeRepository,
        IAttendanceRecordRepository attendanceRepository,
        IHolidayRepository holidayRepository,
        ILeaveBalanceRepository leaveRepository,
        IWorkDayScheduleRepository workScheduleRepository,
        IAttendanceWindowRepository attendanceWindowRepository,
        IAppSettingRepository appSettingRepository,
        CompanyTimeZoneService companyTimeZoneService)
    {
        _employeeRepository = employeeRepository;
        _attendanceRepository = attendanceRepository;
        _holidayRepository = holidayRepository;
        _leaveRepository = leaveRepository;
        _workScheduleRepository = workScheduleRepository;
        _attendanceWindowRepository = attendanceWindowRepository;
        _appSettingRepository = appSettingRepository;
        _companyTimeZoneService = companyTimeZoneService;
    }

    public async Task<OvertimeReportResponse> GenerateAsync(
        List<int>? employeeIds,
        DateOnly from,
        DateOnly to)
    {
        if (from > to)
            throw new ArgumentException(
                "Başlangıç tarihi bitiş tarihinden sonra olamaz.");

        var dayCount = to.DayNumber - from.DayNumber + 1;

        if (dayCount > 366)
            throw new ArgumentException(
                "Rapor tarih aralığı 366 günü aşamaz.");

        if (employeeIds is not null &&
            employeeIds.Any(id => id <= 0))
        {
            throw new ArgumentException(
                "Çalışan ID değerleri geçersiz.");
        }

        var selectedIds = employeeIds?
            .Distinct()
            .ToList();

        var employees =
            await _employeeRepository.GetForAttendanceReportAsync(
                selectedIds);

        if (employees.Count == 0)
        {
            return new OvertimeReportResponse(
                new List<OvertimeReportRow>(),
                new List<OvertimeReportSummary>());
        }

        var actualEmployeeIds = employees
            .Select(e => e.Id)
            .ToList();

        var attendanceRecords =
            await _attendanceRepository.GetForAttendanceReportAsync(
                actualEmployeeIds, from, to);

        var holidays =
            await _holidayRepository.GetForAttendanceReportAsync(
                from, to);

        var approvedLeaves =
            await _leaveRepository.GetApprovedLeavesForReportAsync(
                actualEmployeeIds, from, to);

        var schedules =
            await _workScheduleRepository.GetAllAsync();

        var windows =
            await _attendanceWindowRepository.GetAllAsync();

        var settings =
            await _appSettingRepository.GetAllAsync();

        var companyTimeZone =
            await _companyTimeZoneService.GetCompanyTimeZoneAsync();

        var settingsDictionary = settings.ToDictionary(
            s => s.Key,
            s => s.Value);

        if (!settingsDictionary.TryGetValue(
                "UnpaidBreakThresholdHours", out var thresholdValue) ||
            !decimal.TryParse(
                thresholdValue,
                NumberStyles.Number,
                CultureInfo.InvariantCulture,
                out var unpaidBreakThresholdHours))
        {
            throw new InvalidOperationException(
                "UnpaidBreakThresholdHours ayarı geçersiz.");
        }

        if (!settingsDictionary.TryGetValue(
                "UnpaidBreakMinutes", out var breakValue) ||
            !int.TryParse(
                breakValue,
                NumberStyles.Integer,
                CultureInfo.InvariantCulture,
                out var unpaidBreakMinutes))
        {
            throw new InvalidOperationException(
                "UnpaidBreakMinutes ayarı geçersiz.");
        }

        var calculator = new AttendanceCalculator(companyTimeZone);

        var attendanceLookup = attendanceRecords.ToDictionary(
            r => (r.EmployeeId, r.AttendanceDate));

        var holidayLookup = holidays.ToDictionary(
            h => DateOnly.FromDateTime(h.Date));

        var leaveLookup = approvedLeaves
            .GroupBy(r => r.EmployeeId)
            .ToDictionary(g => g.Key, g => g.ToList());

        var reportRows = new List<OvertimeReportRow>();
        var summaries = new List<OvertimeReportSummary>();

        foreach (var employee in employees)
        {
            var employeeRows = new List<OvertimeReportRow>();

            leaveLookup.TryGetValue(
                employee.Id,
                out var employeeLeaves);

            for (var dayOffset = 0; dayOffset < dayCount; dayOffset++)
            {
                var date = from.AddDays(dayOffset);

                var schedule = schedules
                    .Where(v => v.EffectiveFrom <= date)
                    .OrderByDescending(v => v.EffectiveFrom)
                    .FirstOrDefault();

                var window = windows
                    .Where(v => v.EffectiveFrom <= date)
                    .OrderByDescending(v => v.EffectiveFrom)
                    .FirstOrDefault();

                if (schedule is null || window is null)
                {
                    throw new InvalidOperationException(
                        $"{date} tarihi için etkin çalışma takvimi veya attendance window bulunamadı.");
                }

                attendanceLookup.TryGetValue(
                    (employee.Id, date),
                    out var attendanceRecord);

                holidayLookup.TryGetValue(
                    date,
                    out var holiday);

                var isHoliday = holiday is not null;
                var isHalfDayHoliday =
                    holiday?.IsHalfDay == true;

                var isCoveredByApprovedLeave =
                    employeeLeaves?.Any(r =>
                        r.StartDate <= date &&
                        r.EndDate >= date) == true;

                var context = new DailyContext(
                    date,
                    attendanceRecord,
                    schedule,
                    window,
                    isHoliday,
                    isHalfDayHoliday,
                    isCoveredByApprovedLeave,
                    employee.RequiredHoursPerDay,
                    unpaidBreakThresholdHours,
                    unpaidBreakMinutes);

                var result = calculator.Calculate(context);

                if (result.Overtime <= 0m)
                    continue;

                var reportDayType = result.DayType switch
                {
                    DayType.WorkDay => "Regular",
                    DayType.NonWorkDay => "Weekend",
                    DayType.Holiday => "Holiday",
                    DayType.HalfDayHoliday => "Holiday",
                    _ => throw new InvalidOperationException(
                        "Bilinmeyen gün türü.")
                };

                var row = new OvertimeReportRow(
                    date,
                    employee.Code,
                    $"{employee.FirstName} {employee.LastName}",
                    reportDayType,
                    result.WorkedHours,
                    result.Overtime);

                employeeRows.Add(row);
                reportRows.Add(row);
            }

            var regularOvertime = employeeRows
                .Where(r => r.DayType == "Regular")
                .Sum(r => r.OvertimeHours);

            var weekendOvertime = employeeRows
                .Where(r => r.DayType == "Weekend")
                .Sum(r => r.OvertimeHours);

            var holidayOvertime = employeeRows
                .Where(r => r.DayType == "Holiday")
                .Sum(r => r.OvertimeHours);

            summaries.Add(new OvertimeReportSummary(
                employee.Id,
                employee.Code,
                $"{employee.FirstName} {employee.LastName}",
                regularOvertime,
                weekendOvertime,
                holidayOvertime,
                employeeRows.Sum(r => r.OvertimeHours)));
        }

        return new OvertimeReportResponse(
            reportRows,
            summaries);
    }
}
