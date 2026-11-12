
using Attendance.Domain.Entities;

namespace Attendance.Application.Interfaces;

public interface IWorkDayScheduleRepository
{
    Task<List<WorkDayScheduleVersion>> GetAllAsync();

    Task<WorkDayScheduleVersion?> GetEffectiveScheduleAsync(
        DateOnly date);

    Task<WorkDayScheduleVersion?> GetByEffectiveFromAsync(
        DateOnly effectiveFrom);

    Task AddAsync(WorkDayScheduleVersion version);

    Task SaveChangesAsync();
}
