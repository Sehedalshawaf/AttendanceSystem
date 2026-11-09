using Attendance.Domain.Enums;

namespace Attendance.Domain.Entities;

public class Holiday
{
    public int Id { get; set; }

    public DateTime Date { get; set; }

    public string Name { get; set; } = string.Empty;

    public bool IsHalfDay { get; set; } = false;

    public HolidaySource Source { get; set; } = HolidaySource.Manual;

    public int CreatedByUserId { get; set; }

    public User CreatedByUser { get; set; } = null!;
}