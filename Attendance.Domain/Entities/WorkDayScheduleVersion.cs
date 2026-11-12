
namespace Attendance.Domain.Entities;

public class WorkDayScheduleVersion
{
    public int Id { get; set; }

    public DateOnly EffectiveFrom { get; set; }

    public int CreatedByUserId { get; set; }

    public DateTime CreatedAtUtc { get; set; }

    public User CreatedByUser { get; set; } = null!;

    public ICollection<WorkDayScheduleDay> Days { get; set; }
        = new List<WorkDayScheduleDay>();
}
