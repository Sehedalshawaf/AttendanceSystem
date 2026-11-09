
namespace Attendance.Application.DTOs;

public class CreateHolidayRequest
{
    public DateTime Date { get; set; }

    public string Name { get; set; } = string.Empty;

    public bool IsHalfDay { get; set; } = false;
}
