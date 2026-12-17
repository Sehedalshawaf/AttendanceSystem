
using System.ComponentModel.DataAnnotations;

namespace Attendance.Application.DTOs;

public class CreateHolidayRequest
{
    [Range(typeof(DateTime), "0001-01-02", "9999-12-31")]
    public DateTime Date { get; set; }

    [Required]
    [StringLength(120, MinimumLength = 1)]
    public string Name { get; set; } = string.Empty;

    public bool IsHalfDay { get; set; } = false;
}
