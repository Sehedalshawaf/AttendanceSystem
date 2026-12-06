using Attendance.Domain.Enums;
namespace Attendance.Domain.Entities;

public class AttendanceRecord
{
    public int Id { get; set; }

    public int EmployeeId { get; set; }

    public Employee Employee { get; set; } = null!;

    public DateOnly AttendanceDate { get; set; }

    public DateTime CheckInAtUtc { get; set; }

    public DateTime? CheckOutAtUtc { get; set; }

    public AttendanceSource Source { get; set; }

    public string? Notes { get; set; }
}