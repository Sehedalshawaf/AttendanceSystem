
namespace Attendance.Application.DTOs;

public class UpdateHolidayRequest
{
    public DateTime? Date { get; set; }

    public string? Name { get; set; }

    public bool? IsHalfDay { get; set; }
}
