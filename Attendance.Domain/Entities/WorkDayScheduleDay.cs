
namespace Attendance.Domain.Entities;

public class WorkDayScheduleDay
{
    public int ScheduleVersionId { get; set; }

    public byte DayOfWeek { get; set; }

    public bool IsWorkDay { get; set; }

    public WorkDayScheduleVersion ScheduleVersion { get; set; } = null!;
}
