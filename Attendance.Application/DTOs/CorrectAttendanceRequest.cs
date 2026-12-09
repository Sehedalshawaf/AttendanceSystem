namespace Attendance.Application.DTOs;

public class CorrectAttendanceRequest
{
    public DateTime CheckInAtUtc { get; set; }

    public DateTime? CheckOutAtUtc { get; set; }

    public string? Notes { get; set; }
}
