
using Attendance.Application.DTOs;
using Attendance.Application.Interfaces;
using Attendance.Application.Exceptions;
using Attendance.Domain.Entities;
using Attendance.Domain.Enums;

namespace Attendance.Application.Services;

public class HolidayService
{
    private readonly IHolidayRepository _holidayRepository;
    private readonly TurkishHolidayGenerator _holidayGenerator;

    public HolidayService(
        IHolidayRepository holidayRepository,
        TurkishHolidayGenerator holidayGenerator)
    {
        _holidayRepository = holidayRepository;
        _holidayGenerator = holidayGenerator;
    }

    public async Task<List<Holiday>> GetHolidaysByYearAsync(int year)
    {
        return await _holidayRepository.GetByYearAsync(year);
    }

    public async Task<(List<Holiday> Items, int Total)> GetHolidaysByYearPagedAsync(
    int year,
    int page,
    int pageSize)
{
    return await _holidayRepository.GetByYearPagedAsync(
        year,
        page,
        pageSize);
}

    public async Task<Holiday> CreateHolidayAsync(
        DateTime date,
        string name,
        bool isHalfDay,
        int createdByUserId)
    {
        if (date == default)
            throw new ArgumentException("Invalid holiday date.");

        if (string.IsNullOrWhiteSpace(name) || name.Trim().Length > 120)
            throw new ArgumentException("Holiday name must be 1-120 characters.");

        var normalizedDate = date.Date;

        var existingDates = await _holidayRepository.GetExistingDatesAsync(
            new[] { normalizedDate });

        if (existingDates.Count > 0)
    throw new BusinessException(
        "holiday.date-conflict",
        "Holiday date already exists.");

        var holiday = new Holiday
        {
            Date = normalizedDate,
            Name = name.Trim(),
            IsHalfDay = isHalfDay,
            Source = HolidaySource.Manual,
            CreatedByUserId = createdByUserId
        };

        await _holidayRepository.AddAsync(holiday);
        await _holidayRepository.SaveChangesAsync();

        return holiday;
    }

    public async Task<Holiday?> UpdateHolidayAsync(
        int id,
        DateTime? date,
        string? name,
        bool? isHalfDay)
    {
        var holiday = await _holidayRepository.GetByIdAsync(id);

        if (holiday == null)
            return null;

        if (date.HasValue)
        {
            if (date.Value == default)
                throw new ArgumentException("Invalid holiday date.");

            var normalizedDate = date.Value.Date;

            if (normalizedDate != holiday.Date.Date)
            {
                var existingDates = await _holidayRepository.GetExistingDatesAsync(
                    new[] { normalizedDate });

                if (existingDates.Count > 0)
    throw new BusinessException(
        "holiday.date-conflict",
        "Holiday date already exists.");
            }

            holiday.Date = normalizedDate;
        }

        if (name != null)
        {
            if (string.IsNullOrWhiteSpace(name) || name.Trim().Length > 120)
                throw new ArgumentException("Holiday name must be 1-120 characters.");

            holiday.Name = name.Trim();
        }

        if (isHalfDay.HasValue)
            holiday.IsHalfDay = isHalfDay.Value;

        // Editing a generated holiday promotes it to Manual.
        holiday.Source = HolidaySource.Manual;

        await _holidayRepository.UpdateAsync(holiday);
        await _holidayRepository.SaveChangesAsync();

        return holiday;
    }

    public async Task<List<Holiday>> ImportHolidaysAsync(
        IEnumerable<CreateHolidayRequest> requests,
        int createdByUserId)
    {
        if (requests == null)
            throw new ArgumentException("Holiday list cannot be null.");

        var requestList = requests.ToList();

        if (requestList.Count == 0)
            throw new ArgumentException("Holiday list cannot be empty.");

        foreach (var request in requestList)
        {
            if (request == null)
                throw new ArgumentException("Holiday item cannot be null.");

            if (request.Date == default)
                throw new ArgumentException("Invalid holiday date.");

            if (string.IsNullOrWhiteSpace(request.Name) ||
                request.Name.Trim().Length > 120)
            {
                throw new ArgumentException(
                    "Holiday name must be 1-120 characters.");
            }
        }

        var dates = requestList
            .Select(r => r.Date.Date)
            .ToList();

        var duplicateDates = dates
            .GroupBy(d => d)
            .Where(g => g.Count() > 1)
            .Select(g => g.Key);

        var existingDates = await _holidayRepository.GetExistingDatesAsync(dates);

        var conflictDates = duplicateDates
            .Concat(existingDates)
            .Distinct()
            .OrderBy(d => d)
            .ToList();

        if (conflictDates.Count > 0)
        {
            var dateList = string.Join(
                ", ",
                conflictDates.Select(d => d.ToString("yyyy-MM-dd")));

            throw new BusinessException(
    "holiday.date-conflict",
    $"Holiday dates already exist: {dateList}");
        }

        var holidays = requestList.Select(request => new Holiday
        {
            Date = request.Date.Date,
            Name = request.Name.Trim(),
            IsHalfDay = request.IsHalfDay,
            Source = HolidaySource.Manual,
            CreatedByUserId = createdByUserId
        }).ToList();

        await _holidayRepository.AddRangeAsync(holidays);
        await _holidayRepository.SaveChangesAsync();

        return holidays;
    }

    public async Task<bool> DeleteHolidayAsync(int id)
    {
        var holiday = await _holidayRepository.GetByIdAsync(id);

        if (holiday == null)
            return false;

        await _holidayRepository.DeleteAsync(holiday);
        await _holidayRepository.SaveChangesAsync();

        return true;
    }

    public async Task<List<Holiday>> GenerateHolidaysAsync(
        int year,
        bool force,
        int hijriAdjustment,
        int createdByUserId)
    {
        if (year < 1 || year > 9999)
            throw new ArgumentOutOfRangeException(nameof(year));

        if (hijriAdjustment < -2 || hijriAdjustment > 2)
            throw new ArgumentOutOfRangeException(
                nameof(hijriAdjustment),
                "HijriAdjustment must be between -2 and 2.");

        // Get all holidays for the requested year.
        var existingHolidays =
            await _holidayRepository.GetByYearAsync(year);

        var generatedHolidays = existingHolidays
            .Where(h => h.Source == HolidaySource.Generated)
            .ToList();

        // Without force, do not generate if generated rows already exist.
        if (!force && generatedHolidays.Count > 0)
        {
            var existingList = string.Join(
                ", ",
                generatedHolidays
                    .OrderBy(h => h.Date)
                    .Select(h => $"{h.Date:yyyy-MM-dd} ({h.Name})"));

            throw new BusinessException(
    "holiday.generated-exists",
    $"Generated holidays already exist for {year}: {existingList}");
        }

        // Manual holidays must never be deleted or overwritten.
        var manualDates = existingHolidays
            .Where(h => h.Source == HolidaySource.Manual)
            .Select(h => h.Date.Date)
            .ToHashSet();

        // With force=true, delete only previously generated rows.
        if (force && generatedHolidays.Count > 0)
        {
            await _holidayRepository.DeleteRangeAsync(generatedHolidays);
        }

        var generatedDefinitions = _holidayGenerator.Generate(
            year,
            hijriAdjustment);

        // If a generated date conflicts with a Manual holiday,
        // preserve the Manual holiday and skip that generated date.
        var newHolidays = generatedDefinitions
            .Where(h => !manualDates.Contains(h.Date.Date))
            .Select(h => new Holiday
            {
                Date = h.Date.Date,
                Name = h.Name,
                IsHalfDay = h.IsHalfDay,
                Source = HolidaySource.Generated,
                CreatedByUserId = createdByUserId
            })
            .ToList();

        await _holidayRepository.AddRangeAsync(newHolidays);

        // Save deletions and insertions together.
        await _holidayRepository.SaveChangesAsync();

        return newHolidays;
    }
}
