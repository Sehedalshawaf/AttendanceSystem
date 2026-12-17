
using Attendance.Application.AttendanceWindows;
using Attendance.Application.Interfaces;
using Attendance.Application.Exceptions;
using Attendance.Domain.Entities;

namespace Attendance.Application.Services;

public class AttendanceWindowService
{
    private readonly IAttendanceWindowRepository _repository;

    public AttendanceWindowService(
        IAttendanceWindowRepository repository)
    {
        _repository = repository;
    }

    public Task<List<AttendanceWindowVersion>> GetAllAsync()
    {
        return _repository.GetAllAsync();
    }


public Task<(List<AttendanceWindowVersion> Items, int TotalCount)>
    GetPagedAsync(int page, int pageSize)
{
    return _repository.GetPagedAsync(page, pageSize);
}


    public Task<AttendanceWindowVersion?> GetEffectiveWindowAsync(
        DateOnly date)
    {
        return _repository.GetEffectiveWindowAsync(date);
    }

   public async Task CreateAsync(AttendanceWindowVersion version)
{
    if (!AttendanceWindowRules.IsValid(
        version.DayAnchorLocalTime,
        version.CheckInOpensLocalTime,
        version.CheckInClosesLocalTime,
        version.StartLocalTime,
        version.EndLocalTime,
        version.GraceMinutes))
    {
        throw new BusinessException(
            "attendance-window.invalid",
            "Attendance window saatleri veya GraceMinutes geçersiz.");
    }

    var existing = await _repository.GetByEffectiveFromAsync(version.EffectiveFrom);

    if (existing is not null)
        throw new BusinessException(
            "attendance-window.duplicate",
            "Bu EffectiveFrom tarihi için zaten bir kayıt var.");

    await _repository.AddAsync(version);
    await _repository.SaveChangesAsync();
}
}
