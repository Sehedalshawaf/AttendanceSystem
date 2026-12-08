
using Attendance.Application.Interfaces;
using Attendance.Domain.Entities;
using Attendance.Domain.Enums;

namespace Attendance.Application.Leaves;

public sealed class LeaveService
{
    private readonly ILeaveBalanceRepository _repository;
    private readonly ILeaveBalanceService _balanceService;
    private readonly TimeProvider _timeProvider;

    public LeaveService(
        ILeaveBalanceRepository repository,
        ILeaveBalanceService balanceService,
        TimeProvider timeProvider)
    {
        _repository = repository;
        _balanceService = balanceService;
        _timeProvider = timeProvider;
    }

    public async Task<IReadOnlyList<LeaveResponse>> ListMineAsync(int employeeId)
    {
        var requests = await _repository.GetEmployeeLeaveRequestsAsync(employeeId);

        return requests.Select(ToResponse).ToList();
    }

    public async Task<IReadOnlyList<LeaveResponse>> ListAdminAsync(
        LeaveStatus? status,
        int? employeeId)
    {
        var requests = await _repository.GetAdminLeaveRequestsAsync(status, employeeId);

        return requests.Select(ToResponse).ToList();
    }

    public async Task<LeaveOperationResult> CreateAsync(
        int employeeId,
        CreateLeaveRequest input)
    {
        var start = input.StartDate!.Value;
        var end = input.EndDate!.Value;

        if (start > end)
            return Error(400, "leave.invalid-range");

        var hasOverlap = await _repository.HasApprovedLeaveOverlapAsync(
            employeeId,
            start,
            end);

        if (hasOverlap)
            return Error(409, "leave.overlap");

        var request = new LeaveRequest
        {
            EmployeeId = employeeId,
            StartDate = start,
            EndDate = end,
            Type = input.Type,
            Status = LeaveStatus.Pending,
            Reason = input.Reason,
            CreatedAtUtc = _timeProvider.GetUtcNow().UtcDateTime
        };

        await _repository.AddLeaveRequestAsync(request);
        await _repository.SaveChangesAsync();

        return new(ToResponse(request), 201);
    }

    public async Task<LeaveOperationResult?> CancelAsync(
        int employeeId,
        int id)
    {
        var request = await _repository.GetLeaveRequestByIdAsync(id);

        if (request is null || request.EmployeeId != employeeId)
            return null;

        if (request.Status != LeaveStatus.Pending)
            return Error(409, "leave.invalid-state");

        request.Status = LeaveStatus.Cancelled;

        await _repository.SaveChangesAsync();

        return new(ToResponse(request), 200);
    }

    public async Task<LeaveOperationResult?> DecideAsync(
        int id,
        int adminUserId,
        bool approve)
    {
        var request = await _repository.GetLeaveRequestByIdAsync(id);

        if (request is null)
            return null;

        if (request.Status != LeaveStatus.Pending)
            return Error(409, "leave.invalid-state");

        if (approve)
        {
            var hasOverlap = await _repository.HasApprovedLeaveOverlapAsync(
                request.EmployeeId,
                request.StartDate,
                request.EndDate,
                request.Id);

            if (hasOverlap)
                return Error(409, "leave.overlap");
        }

        if (approve && request.Type == LeaveType.Vacation)
        {
            for (var year = request.StartDate.Year;
                 year <= request.EndDate.Year;
                 year++)
            {
                await _balanceService.EnsureYearRowAsync(
                    request.EmployeeId,
                    year);

                var currentBalance = await _balanceService.GetBalanceAsync(
                    request.EmployeeId,
                    year);

                var prospectiveBalance =
                    await _balanceService.GetBalanceWithAdditionalRequestAsync(
                        request.EmployeeId,
                        year,
                        request);

                if (prospectiveBalance < 0)
                    return Error(409, "leave.exceeds-balance");
            }
        }

        request.Status = approve
            ? LeaveStatus.Approved
            : LeaveStatus.Rejected;

        request.DecidedByUserId = adminUserId;
        request.DecidedAtUtc = _timeProvider.GetUtcNow().UtcDateTime;

        await _repository.SaveChangesAsync();

        return new(ToResponse(request), 200);
    }

    private static LeaveOperationResult Error(int status, string code)
    {
        return new(null, status, code);
    }

    public static LeaveResponse ToResponse(LeaveRequest request)
    {
        return new(
            request.Id,
            request.EmployeeId,
            request.StartDate,
            request.EndDate,
            request.Type,
            request.Status,
            request.Reason,
            request.DecidedByUserId,
            request.DecidedAtUtc,
            request.CreatedAtUtc);
    }
}
