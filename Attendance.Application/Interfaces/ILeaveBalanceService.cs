using Attendance.Domain.Entities;
namespace Attendance.Application.Interfaces;

public interface ILeaveBalanceService
{
    Task<int> GetBalanceAsync(int employeeId, int year);

    Task EnsureYearRowAsync(int employeeId, int year);

    Task<int> GetBalanceWithAdditionalRequestAsync(
    int employeeId,
    int year,
    LeaveRequest? additionalRequest);

    Task<int> AdjustAsync(
    int employeeId,
    int year,
    int delta,
    int changedByUserId,
    string reason);
}