using Attendance.Application.Exceptions;
using System.Globalization;

namespace Attendance.Application.Services;

public sealed record GeneratedHoliday(
    DateTime Date,
    string Name,
    bool IsHalfDay);

public class TurkishHolidayGenerator
{
    public IReadOnlyList<GeneratedHoliday> Generate(
        int year,
        int hijriAdjustment)
    {
        if (year < 1 || year > 9999)
            throw new ArgumentOutOfRangeException(nameof(year));

        var holidays = new List<GeneratedHoliday>
        {
            new(new DateTime(year, 1, 1), "Yılbaşı", false),
            new(new DateTime(year, 4, 23), "Ulusal Egemenlik ve Çocuk Bayramı", false),
            new(new DateTime(year, 5, 1), "Emek ve Dayanışma Günü", false),
            new(new DateTime(year, 5, 19), "Atatürk'ü Anma, Gençlik ve Spor Bayramı", false),
            new(new DateTime(year, 7, 15), "Demokrasi ve Millî Birlik Günü", false),
            new(new DateTime(year, 8, 30), "Zafer Bayramı", false),
            new(new DateTime(year, 10, 28), "Cumhuriyet Bayramı Arifesi", true),
            new(new DateTime(year, 10, 29), "Cumhuriyet Bayramı", false)
        };

        var hijriCalendar = new HijriCalendar
        {
            HijriAdjustment = hijriAdjustment
        };

        var firstHijriYear = hijriCalendar.GetYear(
            new DateTime(year, 1, 1)) - 1;

        var lastHijriYear = hijriCalendar.GetYear(
            new DateTime(year, 12, 31)) + 1;

        for (int hijriYear = firstHijriYear;
             hijriYear <= lastHijriYear;
             hijriYear++)
        {
            // Ramazan Bayramı
            var shawwalStart = hijriCalendar.ToDateTime(
                hijriYear, 10, 1, 0, 0, 0, 0).Date;

            var ramadanArefe = shawwalStart.AddDays(-1);

            AddHolidayIfInYear(
                holidays, ramadanArefe,
                "Ramazan Bayramı Arifesi", true, year);

            for (int day = 0; day < 3; day++)
            {
                AddHolidayIfInYear(
                    holidays,
                    shawwalStart.AddDays(day),
                    "Ramazan Bayramı",
                    false,
                    year);
            }

            // Kurban Bayramı
            var kurbanArefe = hijriCalendar.ToDateTime(
                hijriYear, 12, 9, 0, 0, 0, 0).Date;

            var kurbanStart = kurbanArefe.AddDays(1);

            AddHolidayIfInYear(
                holidays, kurbanArefe,
                "Kurban Bayramı Arifesi", true, year);

            for (int day = 0; day < 4; day++)
            {
                AddHolidayIfInYear(
                    holidays,
                    kurbanStart.AddDays(day),
                    "Kurban Bayramı",
                    false,
                    year);
            }
        }

                var duplicateDates = holidays
            .GroupBy(h => h.Date.Date)
            .Where(g => g.Count() > 1)
            .Select(g => g.Key)
            .ToList();

        if (duplicateDates.Count > 0)
        {
            var dates = string.Join(
                ", ",
                duplicateDates.Select(d => d.ToString("yyyy-MM-dd")));

            throw new BusinessException(
    "holiday.date-conflict",
    $"Duplicate holiday dates generated: {dates}");
        }

        return holidays
            .OrderBy(h => h.Date)
            .ToList();
    }

    private static void AddHolidayIfInYear(
        List<GeneratedHoliday> holidays,
        DateTime date,
        string name,
        bool isHalfDay,
        int year)
    {
        if (date.Year == year)
        {
            holidays.Add(new GeneratedHoliday(
                date,
                name,
                isHalfDay));
        }
    }
}