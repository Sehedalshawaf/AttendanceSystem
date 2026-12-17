
using System.ComponentModel.DataAnnotations;

namespace Attendance.Application.DTOs;

public class UpdateHolidayRequest
{
    [Range(typeof(DateTime), "0001-01-02", "9999-12-31")]
    public DateTime? Date { get; set; }

    [StringLength(120, MinimumLength = 1)]
    public string? Name { get; set; }

    public bool? IsHalfDay { get; set; }
}
