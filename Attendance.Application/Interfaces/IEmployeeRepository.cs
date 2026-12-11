using Attendance.Domain.Entities;

namespace Attendance.Application.Interfaces;

public interface IEmployeeRepository
{
    Task AddAsync(Employee employee);

    Task<int> GetMaxEmployeeCodeNumberAsync();
    void ClearTracking();
    bool IsEmployeeCodeConflict(Exception exception);
    Task<(List<Employee> Items, int TotalCount)> GetAllAsync(
    string? search,
    bool? active,
    int page,
    int pageSize);
    Task<Employee?> GetByIdAsync(int id);
    Task UpdateAsync(Employee employee);
    Task DeactivateAsync(Employee employee);
    Task ReactivateAsync(Employee employee);

    Task<List<Employee>> GetForAttendanceReportAsync(
    List<int>? employeeIds);
}
