
using Attendance.Application.Interfaces;
using Attendance.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Attendance.Infrastructure.Persistence;

public class AppSettingRepository : IAppSettingRepository
{
    private readonly AttendanceDbContext _context;

    public AppSettingRepository(AttendanceDbContext context)
    {
        _context = context;
    }

    public async Task<string?> GetValueAsync(string key)
    {
        return await _context.AppSettings
            .AsNoTracking()
            .Where(setting => setting.Key == key)
            .Select(setting => setting.Value)
            .FirstOrDefaultAsync();
    }

    public async Task<List<AppSetting>> GetAllAsync()
    {
        return await _context.AppSettings
            .AsNoTracking()
            .OrderBy(setting => setting.Key)
            .ToListAsync();
    }

    public async Task<AppSetting?> GetByKeyAsync(string key)
    {
        return await _context.AppSettings
            .FirstOrDefaultAsync(setting => setting.Key == key);
    }

    public Task UpdateAsync(AppSetting setting)
    {
        _context.AppSettings.Update(setting);
        return Task.CompletedTask;
    }

    public async Task SaveChangesAsync()
    {
        await _context.SaveChangesAsync();
    }
}
