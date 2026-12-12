
using Attendance.Application.Interfaces;
using Attendance.Domain.Entities;

namespace Attendance.Application.Reports;

public class MissingAttendanceReportService
{
    private readonly IEmployeeRepository _employeeRepository;
    private readonly IAttendanceRecordRepository _attendanceRepository;
    private readonly IHolidayRepository _holidayRepository;
    private readonly ILeaveBalanceRepository _leaveRepository;
    private readonly IWorkDayScheduleRepository _workScheduleRepository;

    public MissingAttendanceReportService(
        IEmployeeRepository employeeRepository,
        IAttendanceRecordRepository attendanceRepository,
        IHolidayRepository holidayRepository,
        ILeaveBalanceRepository leaveRepository,
        IWorkDayScheduleRepository workScheduleRepository)
    {
        _employeeRepository = employeeRepository;
        _attendanceRepository = attendanceRepository;
        _holidayRepository = holidayRepository;
        _leaveRepository = leaveRepository;
        _workScheduleRepository = workScheduleRepository;
    }

    public async Task<MissingAttendanceReportResponse> GenerateAsync(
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
            return new MissingAttendanceReportResponse(
                new List<MissingAttendanceReportRow>());
        }

        var actualEmployeeIds = employees
            .Select(e => e.Id)
            .ToList();

        // Batch fetch report data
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

        // Prepare lookups
        var attendanceLookup = attendanceRecords.ToDictionary(
            r => (r.EmployeeId, r.AttendanceDate));

        var holidayLookup = holidays
            .GroupBy(h => DateOnly.FromDateTime(h.Date))
            .ToDictionary(
                g => g.Key,
                g => g.Any(h => !h.IsHalfDay));

        var leaveLookup = approvedLeaves
            .GroupBy(r => r.EmployeeId)
            .ToDictionary(g => g.Key, g => g.ToList());

        var reportRows = new List<MissingAttendanceReportRow>();

        foreach (var employee in employees)
        {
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

                if (schedule is null)
                {
                    throw new InvalidOperationException(
                        $"{date} tarihi için etkin çalışma takvimi bulunamadı.");
                }

                var isWorkDay = schedule.Days.Any(day =>
                    day.DayOfWeek == (byte)date.DayOfWeek &&
                    day.IsWorkDay);

                if (!isWorkDay)
                    continue;

                var isFullHoliday =
                    holidayLookup.TryGetValue(date, out var fullHoliday) &&
                    fullHoliday;

                if (isFullHoliday)
                    continue;

                var isCoveredByApprovedLeave =
                    employeeLeaves?.Any(r =>
                        r.StartDate <= date &&
                        r.EndDate >= date) == true;

                if (isCoveredByApprovedLeave)
                    continue;

                attendanceLookup.TryGetValue(
                    (employee.Id, date),
                    out var attendanceRecord);

                string? reason = null;

                if (attendanceRecord is null)
                {
                    reason = "NoCheckIn";
                }
                else if (attendanceRecord.CheckOutAtUtc is null)
                {
                    reason = "MissingCheckOut";
                }

                if (reason is null)
                    continue;

                reportRows.Add(new MissingAttendanceReportRow(
                    date,
                    employee.Code,
                    $"{employee.FirstName} {employee.LastName}",
                    reason));
            }
        }

        return new MissingAttendanceReportResponse(reportRows);
    }
}
