
using System.ComponentModel.DataAnnotations;

namespace Attendance.Api.DTOs;

public class WorkDayScheduleRequest
{
    [Required]
public DateOnly? EffectiveFrom { get; set; }

    [Required]
    [MinLength(7)]
    [MaxLength(7)]
    public List<bool> Days { get; set; } = new();
}
