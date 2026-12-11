using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Attendance.Application.Interfaces;
using Attendance.Domain.Entities;

namespace Attendance.Infrastructure.Persistence;

public class EmployeeRepository : IEmployeeRepository
{
    private readonly AttendanceDbContext _context;

    public EmployeeRepository(AttendanceDbContext context)
    {
        _context = context;
    }

    public async Task AddAsync(Employee employee)
    {
        await _context.Employees.AddAsync(employee);
    }
    public async Task<int> GetMaxEmployeeCodeNumberAsync()
{
    return await _context.Database
        .SqlQueryRaw<int>(
            """
            SELECT COALESCE(
                MAX(CAST(SUBSTRING(Code, 5, 10) AS INT)), 0
            ) AS Value
            FROM Employees
            """
        )
        .SingleAsync();
}
public void ClearTracking()
{
    _context.ChangeTracker.Clear();
}
public bool IsEmployeeCodeConflict(Exception exception)
{
    if (exception is Microsoft.EntityFrameworkCore.DbUpdateException dbException &&
        dbException.InnerException is SqlException sqlException)
    {
        return (sqlException.Number == 2601 ||
                sqlException.Number == 2627) &&
               sqlException.Message.Contains("IX_Employees_Code");
    }

    return false;
}
public async Task<(List<Employee> Items, int TotalCount)> GetAllAsync(
    string? search,
    bool? active,
    int page,
    int pageSize)
{
    var query = _context.Employees
        .IgnoreQueryFilters()
        .AsNoTracking()
        .AsQueryable();

    if (!string.IsNullOrWhiteSpace(search))
    {
        var text = search.Trim();

        query = query.Where(e =>
            e.FirstName.Contains(text) ||
            e.LastName.Contains(text) ||
            e.Code.Contains(text) ||
            e.User.Email.Contains(text));
    }

    if (active.HasValue)
    {
        query = query.Where(e => e.IsActive == active.Value);
    }

    var totalCount = await query.CountAsync();

    var items = await query
        .OrderBy(e => e.Id)
        .Skip((page - 1) * pageSize)
        .Take(pageSize)
        .ToListAsync();

    return (items, totalCount);
}
public async Task<Employee?> GetByIdAsync(int id)
{
    return await _context.Employees
        .IgnoreQueryFilters()
        .AsNoTracking()
        .FirstOrDefaultAsync(e => e.Id == id);
}
public async Task UpdateAsync(Employee employee)
{
    _context.Employees.Update(employee);
    await _context.SaveChangesAsync();
}
public Task DeactivateAsync(Employee employee)
{
    _context.Employees.Update(employee);
    return Task.CompletedTask;
}
public Task ReactivateAsync(Employee employee)
{
    _context.Employees.Update(employee);
    return Task.CompletedTask;
}

public async Task<List<Employee>> GetForAttendanceReportAsync(
    List<int>? employeeIds)
{
    var query = _context.Employees
        .IgnoreQueryFilters()
        .AsNoTracking();

    if (employeeIds is null || employeeIds.Count == 0)
    {
        query = query.Where(e => e.IsActive);
    }
    else
    {
        query = query.Where(e => employeeIds.Contains(e.Id));
    }

    return await query
        .OrderBy(e => e.Code)
        .ToListAsync();
}
}