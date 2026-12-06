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

    Task AddAsync(AttendanceRecord record);

    Task SaveChangesAsync();
}