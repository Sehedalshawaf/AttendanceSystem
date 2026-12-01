
namespace Attendance.Application.Interfaces;

public interface IAppSettingRepository
{
    Task<string?> GetValueAsync(string key);
}
