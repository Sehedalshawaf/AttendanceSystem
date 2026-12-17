
using Attendance.Application.Interfaces;
using Attendance.Application.Exceptions;
using Attendance.Domain.Entities;

namespace Attendance.Application.Services;

public class WorkDayScheduleService
{
    private readonly IWorkDayScheduleRepository _repository;
    private readonly TimeProvider _timeProvider;

    public WorkDayScheduleService(
        IWorkDayScheduleRepository repository,
        TimeProvider timeProvider)
    {
        _repository = repository;
        _timeProvider = timeProvider;
    }

    public async Task<List<WorkDayScheduleVersion>> GetAllAsync()
    {
        return await _repository.GetAllAsync();
    }

    public async Task<(List<WorkDayScheduleVersion> Items, int TotalCount)>
    GetPagedAsync(int page, int pageSize)
{
    return await _repository.GetPagedAsync(page, pageSize);
}

    public async Task<WorkDayScheduleVersion?> GetEffectiveScheduleAsync(
        DateOnly date)
    {
        return await _repository.GetEffectiveScheduleAsync(date);
    }

    public async Task<WorkDayScheduleVersion> CreateAsync(
        DateOnly effectiveFrom,
        IReadOnlyList<bool> days,
        int createdByUserId)
    {
        if (effectiveFrom == default)
            throw new BusinessException(
                "work-schedule.invalid-date",
                "Invalid effective date.");

        if (days == null || days.Count != 7)
            throw new BusinessException(
                "work-schedule.invalid-days",
                "Exactly 7 day flags must be provided.");

        var existing = await _repository.GetByEffectiveFromAsync(
            effectiveFrom);

        if (existing != null)
            throw new BusinessException(
                "work-schedule.duplicate",
                "A schedule version already exists for this date.");

        var version = new WorkDayScheduleVersion
        {
            EffectiveFrom = effectiveFrom,
            CreatedByUserId = createdByUserId,
            CreatedAtUtc = _timeProvider.GetUtcNow().UtcDateTime,
            Days = days.Select((isWorkDay, index) =>
                new WorkDayScheduleDay
                {
                    DayOfWeek = (byte)index,
                    IsWorkDay = isWorkDay
                }).ToList()
        };

        await _repository.AddAsync(version);
        await _repository.SaveChangesAsync();

        return version;
    }
}
