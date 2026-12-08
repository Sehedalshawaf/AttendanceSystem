
using Attendance.Application.Interfaces;
using Attendance.Domain.Entities;

namespace Attendance.Application.Services;

public class LeaveBalanceService : ILeaveBalanceService
{
    private readonly ILeaveBalanceRepository _leaveBalanceRepository;
    private readonly IEmployeeRepository _employeeRepository;
    private readonly IHolidayRepository _holidayRepository;
    private readonly IWorkDayScheduleRepository _workDayScheduleRepository;
    private readonly TimeProvider _timeProvider;

    public LeaveBalanceService(
        ILeaveBalanceRepository leaveBalanceRepository,
        IEmployeeRepository employeeRepository,
        IHolidayRepository holidayRepository,
        IWorkDayScheduleRepository workDayScheduleRepository,
        TimeProvider timeProvider)
    {
        _leaveBalanceRepository = leaveBalanceRepository;
        _employeeRepository = employeeRepository;
        _holidayRepository = holidayRepository;
        _workDayScheduleRepository = workDayScheduleRepository;
        _timeProvider = timeProvider;
    }

    public async Task EnsureYearRowAsync(int employeeId, int year)
    {
        var existing = await _leaveBalanceRepository
            .GetYearBalanceAsync(employeeId, year);

        if (existing != null)
            return;

        var employee = await _employeeRepository.GetByIdAsync(employeeId)
            ?? throw new InvalidOperationException("Employee was not found.");

        var carriedIn = 0;

        if (year > employee.HireDate.Year)
        {
            await EnsureYearRowAsync(employeeId, year - 1);

            carriedIn = await GetBalanceAsync(employeeId, year - 1);
        }

        var balance = new LeaveYearBalance
        {
            EmployeeId = employeeId,
            Year = year,
            Entitlement = employee.AnnualVacationDays,
            CarriedIn = carriedIn,
            CreatedAtUtc = _timeProvider.GetUtcNow().UtcDateTime
        };

        await _leaveBalanceRepository.AddYearBalanceAsync(balance);
        await _leaveBalanceRepository.SaveChangesAsync();
    }

    public async Task<int> GetBalanceAsync(int employeeId, int year)
{
    return await GetBalanceWithAdditionalRequestAsync(
        employeeId, year, null);
}


    public async Task<int> GetBalanceWithAdditionalRequestAsync(
    int employeeId,
    int year,
    LeaveRequest? additionalRequest)
{
    await EnsureYearRowAsync(employeeId, year);

    var row = await _leaveBalanceRepository.GetYearBalanceAsync(
        employeeId, year);

    if (row == null)
        throw new InvalidOperationException("Leave balance was not found.");

    var usedDays = await CountVacationDaysAsync(
        employeeId, year, additionalRequest);

    return row.Entitlement + row.CarriedIn
        + row.ManualAdjustment - usedDays;
}
    public async Task<int> CountVacationDaysAsync(
    int employeeId,
    int year,
    LeaveRequest? additionalRequest = null)
    {
        var startDate = new DateOnly(year, 1, 1);
        var endDate = new DateOnly(year, 12, 31);

        var requests = await _leaveBalanceRepository
            .GetApprovedVacationRequestsAsync(
                employeeId,
                startDate,
                endDate);
        if (additionalRequest != null)
{
    requests.Add(additionalRequest);
}

        var holidays = await _holidayRepository.GetByYearAsync(year);

        var fullHolidayDates = holidays
            .Where(h => !h.IsHalfDay)
            .Select(h => DateOnly.FromDateTime(h.Date))
            .ToHashSet();

        var usedDates = new HashSet<DateOnly>();

        foreach (var request in requests)
        {
            var from = request.StartDate < startDate
                ? startDate
                : request.StartDate;

            var to = request.EndDate > endDate
                ? endDate
                : request.EndDate;

            for (var date = from; date <= to; date = date.AddDays(1))
            {
                var schedule = await _workDayScheduleRepository
                    .GetEffectiveScheduleAsync(date);

                var isWorkDay = schedule?.Days
                    .SingleOrDefault(d => d.DayOfWeek == (byte)date.DayOfWeek)
                    ?.IsWorkDay == true;

                if (isWorkDay && !fullHolidayDates.Contains(date))
                    usedDates.Add(date);
            }
        }

        return usedDates.Count;
    }

    public async Task<int> AdjustAsync(
    int employeeId,
    int year,
    int delta,
    int changedByUserId,
    string reason)
{
    await EnsureYearRowAsync(employeeId, year);

    var balance = await _leaveBalanceRepository.GetYearBalanceAsync(
        employeeId,
        year);

    if (balance == null)
        throw new InvalidOperationException("Leave year balance not found.");

    var before = balance.ManualAdjustment;
    var after = before + delta;

    balance.ManualAdjustment = after;

    var audit = new LeaveBalanceAudit
    {
        EmployeeId = employeeId,
        Year = year,
        DeltaBefore = before,
        DeltaAfter = after,
        ChangedByUserId = changedByUserId,
        ChangedAtUtc = _timeProvider.GetUtcNow().UtcDateTime,
        Reason = reason
    };

    await _leaveBalanceRepository.AddAuditAsync(audit);
    await _leaveBalanceRepository.SaveChangesAsync();

    return await GetBalanceAsync(employeeId, year);
}
}
