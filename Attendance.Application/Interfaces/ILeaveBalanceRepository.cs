
using Attendance.Domain.Entities;
using Attendance.Domain.Enums;

namespace Attendance.Application.Interfaces;

public interface ILeaveBalanceRepository
{
    // Leave year balance
    Task<LeaveYearBalance?> GetYearBalanceAsync(int employeeId, int year);
    Task AddYearBalanceAsync(LeaveYearBalance balance);

    // Approved vacation requests for balance calculation
    Task<List<LeaveRequest>> GetApprovedVacationRequestsAsync(
        int employeeId,
        DateOnly startDate,
        DateOnly endDate);

    // Employee leave requests
    Task<List<LeaveRequest>> GetEmployeeLeaveRequestsAsync(int employeeId);

    // Admin leave requests
    Task<List<LeaveRequest>> GetAdminLeaveRequestsAsync(
        LeaveStatus? status,
        int? employeeId);

    Task<(List<LeaveRequest> Items, int Total)> GetAdminLeaveRequestsPagedAsync(
    LeaveStatus? status,
    int? employeeId,
    int page,
    int pageSize);

    // Find a leave request for update
    Task<LeaveRequest?> GetLeaveRequestByIdAsync(int id);

    // Check approved leave date overlap
    Task<bool> HasApprovedLeaveOverlapAsync(
        int employeeId,
        DateOnly startDate,
        DateOnly endDate,
        int? exceptLeaveRequestId = null);

    // Add a new leave request
    Task AddLeaveRequestAsync(LeaveRequest request);

    Task AddAuditAsync(LeaveBalanceAudit audit);

    // Save changes
    Task SaveChangesAsync();

    Task<List<LeaveRequest>> GetApprovedLeavesForReportAsync(
    List<int> employeeIds,
    DateOnly from,
    DateOnly to);
}
