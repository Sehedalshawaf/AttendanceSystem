namespace Attendance.Api.DTOs;

public class WorkDayScheduleRequest
{
    public DateOnly EffectiveFrom { get; set; }

    public List<bool> Days { get; set; } = new();
}