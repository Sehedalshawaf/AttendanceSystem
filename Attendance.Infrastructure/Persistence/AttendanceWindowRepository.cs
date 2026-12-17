using Attendance.Application.Interfaces;
using Attendance.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Attendance.Infrastructure.Persistence;

public class AttendanceWindowRepository : IAttendanceWindowRepository, IEffectiveConfig
{
    private readonly AttendanceDbContext _context;

    public AttendanceWindowRepository(AttendanceDbContext context)
    {
        _context = context;
    }

    public async Task<List<AttendanceWindowVersion>> GetAllAsync()
    {
        return await _context.AttendanceWindowVersions
            .AsNoTracking()
            .OrderByDescending(v => v.EffectiveFrom)
            .ToListAsync();
    }


public async Task<(List<AttendanceWindowVersion> Items, int TotalCount)>
    GetPagedAsync(int page, int pageSize)
{
    var query = _context.AttendanceWindowVersions
        .AsNoTracking()
        .OrderByDescending(v => v.EffectiveFrom);

    var totalCount = await query.CountAsync();

    var items = await query
        .Skip((page - 1) * pageSize)
        .Take(pageSize)
        .ToListAsync();

    return (items, totalCount);
}


    public async Task<AttendanceWindowVersion?> GetEffectiveWindowAsync(
        DateOnly date)
    {
        return await _context.AttendanceWindowVersions
            .AsNoTracking()
            .Where(v => v.EffectiveFrom <= date)
            .OrderByDescending(v => v.EffectiveFrom)
            .FirstOrDefaultAsync();
    }

    public async Task<AttendanceWindowVersion?> GetByEffectiveFromAsync(
        DateOnly effectiveFrom)
    {
        return await _context.AttendanceWindowVersions
            .FirstOrDefaultAsync(v => v.EffectiveFrom == effectiveFrom);
    }

    public async Task AddAsync(AttendanceWindowVersion version)
    {
        await _context.AttendanceWindowVersions.AddAsync(version);
    }

    public async Task SaveChangesAsync()
    {
        await _context.SaveChangesAsync();
    }

    public async Task<AttendanceWindowVersion?> GetAttendanceWindow(
        DateOnly date)
    {
        return await GetEffectiveWindowAsync(date);
    }
}


