
using Attendance.Application.Interfaces;

namespace Attendance.Application.Services;

public class CompanyTimeZoneService
{
    private readonly IAppSettingRepository _repository;
    private readonly TimeProvider _timeProvider;

    public CompanyTimeZoneService(
        IAppSettingRepository repository,
        TimeProvider timeProvider)
    {
        _repository = repository;
        _timeProvider = timeProvider;
    }

    public async Task<TimeZoneInfo> GetCompanyTimeZoneAsync()
    {
        var timeZoneId = await _repository.GetValueAsync("CompanyTimeZoneId");

        if (string.IsNullOrWhiteSpace(timeZoneId))
        {
            throw new InvalidOperationException(
                "CompanyTimeZoneId ayarı AppSettings tablosunda bulunamadı.");
        }

        try
        {
            return TimeZoneInfo.FindSystemTimeZoneById(timeZoneId);
        }
        catch (TimeZoneNotFoundException ex)
        {
            throw new InvalidOperationException(
                $"Geçersiz şirket saat dilimi: {timeZoneId}", ex);
        }
    }

    public async Task<DateOnly> GetCompanyDateAsync()
    {
        var timeZone = await GetCompanyTimeZoneAsync();

        var companyTime = TimeZoneInfo.ConvertTime(
            _timeProvider.GetUtcNow(),
            timeZone);

        return DateOnly.FromDateTime(companyTime.DateTime);
    }
}
