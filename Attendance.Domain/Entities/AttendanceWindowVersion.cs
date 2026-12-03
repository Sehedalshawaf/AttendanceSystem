namespace Attendance.Domain.Entities;

public class AttendanceWindowVersion
{
    public int Id { get; set; }

    public DateOnly EffectiveFrom { get; set; }

    public TimeOnly DayAnchorLocalTime { get; set; }

    public TimeOnly StartLocalTime { get; set; }

    public TimeOnly EndLocalTime { get; set; }

    public TimeOnly CheckInOpensLocalTime { get; set; }

    public TimeOnly CheckInClosesLocalTime { get; set; }

    public int GraceMinutes { get; set; }
}
