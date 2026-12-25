using Attendance.Application.Interfaces;
using Attendance.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Attendance.Infrastructure.Persistence;

public class AttendanceRecordRepository : IAttendanceRecordRepository
{
    private readonly AttendanceDbContext _context;

    public AttendanceRecordRepository(AttendanceDbContext context)
    {
        _context = context;
    }

    public async Task<AttendanceRecord?> GetByEmployeeAndAttendanceDateAsync(
        int employeeId,
        DateOnly attendanceDate)
    {
        return await _context.AttendanceRecords
            .AsNoTracking()
            .FirstOrDefaultAsync(record =>
                record.EmployeeId == employeeId &&
                record.AttendanceDate == attendanceDate);
    }

    


public async Task<List<AttendanceRecord>> GetRecordsForCheckoutAsync(
    int employeeId,
    DateOnly currentAttendanceDate,
    DateOnly previousAttendanceDate)
{
    return await _context.AttendanceRecords
        .Where(r =>
            r.EmployeeId == employeeId &&
            (r.AttendanceDate == currentAttendanceDate ||
             r.AttendanceDate == previousAttendanceDate))
        .OrderBy(r => r.AttendanceDate)
        .ThenBy(r => r.CheckInAtUtc)
        .ToListAsync();
}




    public async Task<List<AttendanceRecord>> GetByEmployeeAndDateRangeAsync(
        int employeeId,
        DateOnly from,
        DateOnly to)
    {
        return await _context.AttendanceRecords
            .AsNoTracking()
            .Where(record =>
                record.EmployeeId == employeeId &&
                record.AttendanceDate >= from &&
                record.AttendanceDate <= to)
            .OrderByDescending(record => record.AttendanceDate)
            .ToListAsync();
    }

    public Task<bool> EmployeeExistsAsync(int employeeId)
    {
        return _context.Employees
            .IgnoreQueryFilters()
            .AnyAsync(employee => employee.Id == employeeId);
    }

    public async Task<AttendanceRecord?> GetByIdForUpdateAsync(int id)
    {
        return await _context.AttendanceRecords
            .FirstOrDefaultAsync(record => record.Id == id);
    }

    public async Task<List<AttendanceRecord>> GetAdminRecordsAsync(
        int? employeeId,
        DateOnly? from,
        DateOnly? to)
    {
        var query = _context.AttendanceRecords
            .AsNoTracking()
            .AsQueryable();

        if (employeeId.HasValue)
            query = query.Where(record => record.EmployeeId == employeeId.Value);

        if (from.HasValue)
            query = query.Where(record => record.AttendanceDate >= from.Value);

        if (to.HasValue)
            query = query.Where(record => record.AttendanceDate <= to.Value);

        return await query
            .OrderByDescending(record => record.AttendanceDate)
            .ThenBy(record => record.EmployeeId)
            .ToListAsync();
    }

    public async Task<(List<AttendanceRecord> Items, int TotalCount)>
    GetAdminRecordsPagedAsync(
        int? employeeId,
        DateOnly? from,
        DateOnly? to,
        int page,
        int pageSize)
{
    var query = _context.AttendanceRecords
        .AsNoTracking()
        .AsQueryable();

    if (employeeId.HasValue)
        query = query.Where(record =>
            record.EmployeeId == employeeId.Value);

    if (from.HasValue)
        query = query.Where(record =>
            record.AttendanceDate >= from.Value);

    if (to.HasValue)
        query = query.Where(record =>
            record.AttendanceDate <= to.Value);

    var totalCount = await query.CountAsync();

    var items = await query
        .OrderByDescending(record => record.AttendanceDate)
        .ThenBy(record => record.EmployeeId)
        .Skip((page - 1) * pageSize)
        .Take(pageSize)
        .ToListAsync();

    return (items, totalCount);
}

    public async Task AddAuditAsync(AttendanceRecordAudit audit)
    {
        await _context.AttendanceRecordAudits.AddAsync(audit);
    }

    public async Task AddAsync(AttendanceRecord record)
    {
        await _context.AttendanceRecords.AddAsync(record);
    }

    public async Task SaveChangesAsync()
    {
        await _context.SaveChangesAsync();
    }

    public async Task<List<AttendanceRecord>> GetForAttendanceReportAsync(
    List<int> employeeIds,
    DateOnly from,
    DateOnly to)
{
    return await _context.AttendanceRecords
        .AsNoTracking()
        .Where(r =>
            employeeIds.Contains(r.EmployeeId) &&
            r.AttendanceDate >= from &&
            r.AttendanceDate <= to)
        .OrderBy(r => r.AttendanceDate)
        .ThenBy(r => r.EmployeeId)
        .ToListAsync();
}
}