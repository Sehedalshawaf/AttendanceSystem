
using Attendance.Application.Services;
using Xunit;

namespace Attendance.Tests.Unit;

public class TurkishHolidayGeneratorTests
{
    private readonly TurkishHolidayGenerator _generator = new();

    [Theory]
    [InlineData(2024)]
    [InlineData(2025)]
    [InlineData(2026)]
    public void Generate_ReturnsCorrectFixedHolidays(int year)
    {
        var holidays = _generator.Generate(year, 0);

        Assert.Contains(holidays, h =>
            h.Date == new DateTime(year, 1, 1)
            && h.Name == "Yılbaşı"
            && !h.IsHalfDay);

        Assert.Contains(holidays, h =>
            h.Date == new DateTime(year, 4, 23)
            && h.Name == "Ulusal Egemenlik ve Çocuk Bayramı");

        Assert.Contains(holidays, h =>
            h.Date == new DateTime(year, 5, 1)
            && h.Name == "Emek ve Dayanışma Günü");

        Assert.Contains(holidays, h =>
            h.Date == new DateTime(year, 5, 19)
            && h.Name == "Atatürk'ü Anma, Gençlik ve Spor Bayramı");

        Assert.Contains(holidays, h =>
            h.Date == new DateTime(year, 7, 15)
            && h.Name == "Demokrasi ve Millî Birlik Günü");

        Assert.Contains(holidays, h =>
            h.Date == new DateTime(year, 8, 30)
            && h.Name == "Zafer Bayramı");

        Assert.Contains(holidays, h =>
            h.Date == new DateTime(year, 10, 28)
            && h.IsHalfDay);

        Assert.Contains(holidays, h =>
            h.Date == new DateTime(year, 10, 29)
            && h.Name == "Cumhuriyet Bayramı");
    }

    [Fact]
    public void Generate_ReturnsHolidaysInDateOrder()
    {
        var holidays = _generator.Generate(2026, 0);

        var dates = holidays.Select(h => h.Date).ToList();

        Assert.Equal(dates.OrderBy(d => d), dates);
    }

    [Fact]
    public void Generate_2025_ReturnsDiyanetBayramDates()
    {
        var holidays = _generator.Generate(2025, 0);

        // Ramazan Bayramı
        Assert.Contains(holidays, h =>
            h.Date == new DateTime(2025, 3, 29)
            && h.Name == "Ramazan Bayramı Arifesi"
            && h.IsHalfDay);

        for (int day = 30; day <= 31; day++)
        {
            Assert.Contains(holidays, h =>
                h.Date == new DateTime(2025, 3, day)
                && h.Name == "Ramazan Bayramı"
                && !h.IsHalfDay);
        }

        Assert.Contains(holidays, h =>
            h.Date == new DateTime(2025, 4, 1)
            && h.Name == "Ramazan Bayramı"
            && !h.IsHalfDay);

        // Kurban Bayramı
        Assert.Contains(holidays, h =>
            h.Date == new DateTime(2025, 6, 5)
            && h.Name == "Kurban Bayramı Arifesi"
            && h.IsHalfDay);

        for (int day = 6; day <= 9; day++)
        {
            Assert.Contains(holidays, h =>
                h.Date == new DateTime(2025, 6, day)
                && h.Name == "Kurban Bayramı"
                && !h.IsHalfDay);
        }
    }
    [Fact]
public void Generate_AppliesHijriAdjustment()
{
    var originalHolidays = _generator.Generate(2025, 0);
    var adjustedHolidays = _generator.Generate(2025, 1);

    var originalBayramDates = originalHolidays
        .Where(h => h.Name.Contains("Bayram"))
        .Select(h => h.Date)
        .OrderBy(d => d)
        .ToList();

    var adjustedBayramDates = adjustedHolidays
        .Where(h => h.Name.Contains("Bayram"))
        .Select(h => h.Date)
        .OrderBy(d => d)
        .ToList();

    Assert.False(
        originalBayramDates.SequenceEqual(adjustedBayramDates));
}
}
