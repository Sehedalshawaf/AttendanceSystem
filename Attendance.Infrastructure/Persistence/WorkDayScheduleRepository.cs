
using Attendance.Application.Interfaces;
using Attendance.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Attendance.Infrastructure.Persistence;

public class WorkDayScheduleRepository : IWorkDayScheduleRepository
{
    private readonly AttendanceDbContext _context;

    public WorkDayScheduleRepository(AttendanceDbContext context)
    {
        _context = context;
    }

    public async Task<List<WorkDayScheduleVersion>> GetAllAsync()
    {
        return await _context.WorkDayScheduleVersions
            .AsNoTracking()
            .Include(v => v.Days)
            .OrderByDescending(v => v.EffectiveFrom)
            .ToListAsync();
    }


public async Task<(List<WorkDayScheduleVersion> Items, int TotalCount)>
    GetPagedAsync(int page, int pageSize)
{
    var query = _context.WorkDayScheduleVersions
        .AsNoTracking()
        .Include(v => v.Days)
        .OrderByDescending(v => v.EffectiveFrom);

    var totalCount = await query.CountAsync();

    var items = await query
        .Skip((page - 1) * pageSize)
        .Take(pageSize)
        .ToListAsync();

    return (items, totalCount);
}


    public async Task<WorkDayScheduleVersion?> GetEffectiveScheduleAsync(
        DateOnly date)
    {
        return await _context.WorkDayScheduleVersions
            .AsNoTracking()
            .Include(v => v.Days)
            .Where(v => v.EffectiveFrom <= date)
            .OrderByDescending(v => v.EffectiveFrom)
            .FirstOrDefaultAsync();
    }

    public async Task<WorkDayScheduleVersion?> GetByEffectiveFromAsync(
        DateOnly effectiveFrom)
    {
        return await _context.WorkDayScheduleVersions
            .FirstOrDefaultAsync(v => v.EffectiveFrom == effectiveFrom);
    }

    public async Task AddAsync(WorkDayScheduleVersion version)
    {
        await _context.WorkDayScheduleVersions.AddAsync(version);
    }

    public async Task SaveChangesAsync()
    {
        await _context.SaveChangesAsync();
    }
}
