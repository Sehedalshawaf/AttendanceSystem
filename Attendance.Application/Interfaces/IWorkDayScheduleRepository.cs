
using Attendance.Domain.Entities;

namespace Attendance.Application.Interfaces;

public interface IWorkDayScheduleRepository
{
    Task<List<WorkDayScheduleVersion>> GetAllAsync();


Task<(List<WorkDayScheduleVersion> Items, int TotalCount)>
    GetPagedAsync(int page, int pageSize);


    Task<WorkDayScheduleVersion?> GetEffectiveScheduleAsync(
        DateOnly date);

    Task<WorkDayScheduleVersion?> GetByEffectiveFromAsync(
        DateOnly effectiveFrom);

    Task AddAsync(WorkDayScheduleVersion version);

    Task SaveChangesAsync();
}
