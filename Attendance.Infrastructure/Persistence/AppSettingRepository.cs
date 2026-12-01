
using Attendance.Application.Interfaces;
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
}
