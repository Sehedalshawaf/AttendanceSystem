
using Attendance.Domain.Entities;

namespace Attendance.Application.Interfaces;

public interface IAppSettingRepository
{
    Task<string?> GetValueAsync(string key);

    Task<List<AppSetting>> GetAllAsync();

    Task<(List<AppSetting> Items, int TotalCount)> GetPagedAsync(
        int page,
        int pageSize);

    Task<AppSetting?> GetByKeyAsync(string key);

    Task UpdateAsync(AppSetting setting);

    Task SaveChangesAsync();
}
