
using Attendance.Application.Interfaces;
using Attendance.Domain.Entities;
using Attendance.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace Attendance.Infrastructure.Persistence;

public class LeaveBalanceRepository : ILeaveBalanceRepository
{
    private readonly AttendanceDbContext _context;

    public LeaveBalanceRepository(AttendanceDbContext context)
    {
        _context = context;
    }

    // Leave year balance
    public async Task<LeaveYearBalance?> GetYearBalanceAsync(
        int employeeId,
        int year)
    {
        return await _context.LeaveYearBalances
            .FirstOrDefaultAsync(b =>
                b.EmployeeId == employeeId &&
                b.Year == year);
    }

    public async Task AddYearBalanceAsync(LeaveYearBalance balance)
    {
        await _context.LeaveYearBalances.AddAsync(balance);
    }

    // Approved vacation requests for balance calculation
    public async Task<List<LeaveRequest>> GetApprovedVacationRequestsAsync(
        int employeeId,
        DateOnly startDate,
        DateOnly endDate)
    {
        return await _context.LeaveRequests
            .AsNoTracking()
            .Where(r =>
                r.EmployeeId == employeeId &&
                r.Type == LeaveType.Vacation &&
                r.Status == LeaveStatus.Approved &&
                r.StartDate <= endDate &&
                r.EndDate >= startDate)
            .OrderBy(r => r.StartDate)
            .ToListAsync();
    }

    // Employee leave requests
    public async Task<List<LeaveRequest>> GetEmployeeLeaveRequestsAsync(
        int employeeId)
    {
        return await _context.LeaveRequests
            .AsNoTracking()
            .Where(r => r.EmployeeId == employeeId)
            .OrderByDescending(r => r.CreatedAtUtc)
            .ToListAsync();
    }

    // Admin leave requests
    public async Task<List<LeaveRequest>> GetAdminLeaveRequestsAsync(
        LeaveStatus? status,
        int? employeeId)
    {
        var query = _context.LeaveRequests
            .AsNoTracking()
            .AsQueryable();

        if (status.HasValue)
            query = query.Where(r => r.Status == status.Value);

        if (employeeId.HasValue)
            query = query.Where(r => r.EmployeeId == employeeId.Value);

        return await query
            .OrderByDescending(r => r.CreatedAtUtc)
            .ToListAsync();
    }

    public async Task<(List<LeaveRequest> Items, int Total)> GetAdminLeaveRequestsPagedAsync(
    LeaveStatus? status,
    int? employeeId,
    int page,
    int pageSize)
{
    var query = _context.LeaveRequests
        .AsNoTracking()
        .AsQueryable();

    if (status.HasValue)
        query = query.Where(r => r.Status == status.Value);

    if (employeeId.HasValue)
        query = query.Where(r => r.EmployeeId == employeeId.Value);

    var total = await query.CountAsync();

    var items = await query
        .OrderByDescending(r => r.CreatedAtUtc)
        .Skip((page - 1) * pageSize)
        .Take(pageSize)
        .ToListAsync();

    return (items, total);
}

    // Find a leave request for update
    public async Task<LeaveRequest?> GetLeaveRequestByIdAsync(int id)
    {
        return await _context.LeaveRequests
            .FirstOrDefaultAsync(r => r.Id == id);
    }

    // Check approved leave date overlap
    public async Task<bool> HasApprovedLeaveOverlapAsync(
        int employeeId,
        DateOnly startDate,
        DateOnly endDate,
        int? exceptLeaveRequestId = null)
    {
        return await _context.LeaveRequests.AnyAsync(r =>
            r.EmployeeId == employeeId &&
            r.Status == LeaveStatus.Approved &&
            (!exceptLeaveRequestId.HasValue ||
             r.Id != exceptLeaveRequestId.Value) &&
            r.StartDate <= endDate &&
            r.EndDate >= startDate);
    }

    // Add a new leave request
    public async Task AddLeaveRequestAsync(LeaveRequest request)
    {
        await _context.LeaveRequests.AddAsync(request);
    }

    // Add balance audit
    public async Task AddAuditAsync(LeaveBalanceAudit audit)
    {
        await _context.LeaveBalanceAudits.AddAsync(audit);
    }

    // Save changes
    public async Task SaveChangesAsync()
    {
        await _context.SaveChangesAsync();
    }

    public async Task<List<LeaveRequest>> GetApprovedLeavesForReportAsync(
    List<int> employeeIds,
    DateOnly from,
    DateOnly to)
{
    return await _context.LeaveRequests
        .AsNoTracking()
        .Where(r =>
            employeeIds.Contains(r.EmployeeId) &&
            r.Status == LeaveStatus.Approved &&
            r.StartDate <= to &&
            r.EndDate >= from)
        .OrderBy(r => r.StartDate)
        .ToListAsync();
}
}
