namespace Attendance.Api.DTOs;

public class AttendanceWindowResponse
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

public class AttendanceWindowHistoryResponse
{
    public AttendanceWindowResponse? Current { get; set; }

    public List<AttendanceWindowResponse> History { get; set; } = new();
}