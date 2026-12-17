
using Attendance.Domain.Entities;

namespace Attendance.Application.Interfaces;

public interface IHolidayRepository
{
    Task<List<Holiday>> GetByYearAsync(int year);

    Task<(List<Holiday> Items, int Total)> GetByYearPagedAsync(
        int year,
        int page,
        int pageSize);

    Task<Holiday?> GetByIdAsync(int id);
    Task AddAsync(Holiday holiday);
    Task AddRangeAsync(IEnumerable<Holiday> holidays);
    Task UpdateAsync(Holiday holiday);
    Task DeleteAsync(Holiday holiday);
    Task<List<DateTime>> GetExistingDatesAsync(IEnumerable<DateTime> dates);
    Task<List<Holiday>> GetGeneratedByYearAsync(int year);
    Task DeleteRangeAsync(IEnumerable<Holiday> holidays);
    Task SaveChangesAsync();

    Task<List<Holiday>> GetForAttendanceReportAsync(
    DateOnly from,
    DateOnly to);
}
