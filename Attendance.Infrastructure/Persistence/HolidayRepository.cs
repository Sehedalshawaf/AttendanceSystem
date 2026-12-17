
using Attendance.Application.Interfaces;
using Attendance.Domain.Entities;
using Attendance.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace Attendance.Infrastructure.Persistence;

public class HolidayRepository : IHolidayRepository
{
    private readonly AttendanceDbContext _context;

    public HolidayRepository(AttendanceDbContext context)
    {
        _context = context;
    }

    public async Task<List<Holiday>> GetByYearAsync(int year)
    {
        return await _context.Holidays
            .AsNoTracking()
            .Where(h => h.Date.Year == year)
            .OrderBy(h => h.Date)
            .ToListAsync();
    }

    public async Task<(List<Holiday> Items, int Total)> GetByYearPagedAsync(
    int year,
    int page,
    int pageSize)
{
    var query = _context.Holidays
        .AsNoTracking()
        .Where(h => h.Date.Year == year);

    var total = await query.CountAsync();

    var items = await query
        .OrderBy(h => h.Date)
        .Skip((page - 1) * pageSize)
        .Take(pageSize)
        .ToListAsync();

    return (items, total);
}

    public async Task<Holiday?> GetByIdAsync(int id)
    {
        return await _context.Holidays
            .FirstOrDefaultAsync(h => h.Id == id);
    }

    public async Task AddAsync(Holiday holiday)
    {
        await _context.Holidays.AddAsync(holiday);
    }

    public async Task AddRangeAsync(IEnumerable<Holiday> holidays)
    {
        await _context.Holidays.AddRangeAsync(holidays);
    }

    public Task UpdateAsync(Holiday holiday)
    {
        _context.Holidays.Update(holiday);
        return Task.CompletedTask;
    }

    public Task DeleteAsync(Holiday holiday)
    {
        _context.Holidays.Remove(holiday);
        return Task.CompletedTask;
    }

    public async Task<List<DateTime>> GetExistingDatesAsync(
        IEnumerable<DateTime> dates)
    {
        var dateList = dates.Select(d => d.Date).Distinct().ToList();

        return await _context.Holidays
            .Where(h => dateList.Contains(h.Date))
            .Select(h => h.Date)
            .ToListAsync();
    }

    public async Task<List<Holiday>> GetGeneratedByYearAsync(int year)
    {
        return await _context.Holidays
            .Where(h => h.Date.Year == year &&
                        h.Source == HolidaySource.Generated)
            .OrderBy(h => h.Date)
            .ToListAsync();
    }

    public Task DeleteRangeAsync(IEnumerable<Holiday> holidays)
    {
        _context.Holidays.RemoveRange(holidays);
        return Task.CompletedTask;
    }

    public async Task SaveChangesAsync()
    {
        await _context.SaveChangesAsync();
    }

    public async Task<List<Holiday>> GetForAttendanceReportAsync(
    DateOnly from,
    DateOnly to)
{
    var startDate = from.ToDateTime(TimeOnly.MinValue);
    var endDate = to.ToDateTime(TimeOnly.MaxValue);

    return await _context.Holidays
        .AsNoTracking()
        .Where(h => h.Date >= startDate && h.Date <= endDate)
        .OrderBy(h => h.Date)
        .ToListAsync();
}
}
