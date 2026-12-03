
using Attendance.Domain.Entities;

namespace Attendance.Application.Interfaces;

public interface IEffectiveConfig
{
    Task<AttendanceWindowVersion?> GetAttendanceWindow(DateOnly date);
}
