using Attendance.Domain.Entities;

namespace Attendance.Application.Interfaces;

public interface IAttendanceRecordRepository
{
    Task<AttendanceRecord?> GetByEmployeeAndAttendanceDateAsync(
        int employeeId,
        DateOnly attendanceDate);

    Task<List<AttendanceRecord>> GetRecordsForCheckoutAsync(
        int employeeId,
        DateOnly currentAttendanceDate,
        DateOnly previousAttendanceDate);

    Task<List<AttendanceRecord>> GetByEmployeeAndDateRangeAsync(
        int employeeId,
        DateOnly from,
        DateOnly to);

    Task<bool> EmployeeExistsAsync(int employeeId);

    Task<AttendanceRecord?> GetByIdForUpdateAsync(int id);

    Task<List<AttendanceRecord>> GetAdminRecordsAsync(
        int? employeeId,
        DateOnly? from,
        DateOnly? to);


    Task<(List<AttendanceRecord> Items, int TotalCount)>
    GetAdminRecordsPagedAsync(
        int? employeeId,
        DateOnly? from,
        DateOnly? to,
        int page,
        int pageSize);

    Task AddAsync(AttendanceRecord record);

    Task AddAuditAsync(AttendanceRecordAudit audit);

    Task SaveChangesAsync();

    Task<List<AttendanceRecord>> GetForAttendanceReportAsync(
    List<int> employeeIds,
    DateOnly from,
    DateOnly to);
}
