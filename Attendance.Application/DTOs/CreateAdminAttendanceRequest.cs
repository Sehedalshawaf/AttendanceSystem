namespace Attendance.Application.DTOs;

public class CreateAdminAttendanceRequest
{
    public int EmployeeId { get; set; }

    public DateOnly AttendanceDate { get; set; }

    public DateTime CheckInAtUtc { get; set; }

    public DateTime? CheckOutAtUtc { get; set; }

    public string? Notes { get; set; }
}
