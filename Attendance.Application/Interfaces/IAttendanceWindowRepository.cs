using Attendance.Domain.Entities;

namespace Attendance.Application.Interfaces;

public interface IAttendanceWindowRepository
{
    Task<List<AttendanceWindowVersion>> GetAllAsync();

    Task<AttendanceWindowVersion?> GetEffectiveWindowAsync(
        DateOnly date);

    Task<AttendanceWindowVersion?> GetByEffectiveFromAsync(
        DateOnly effectiveFrom);

    Task AddAsync(AttendanceWindowVersion version);

    Task SaveChangesAsync();
}
