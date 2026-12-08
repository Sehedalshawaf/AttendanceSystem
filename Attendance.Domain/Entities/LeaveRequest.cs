using Attendance.Domain.Enums;

namespace Attendance.Domain.Entities;

public class LeaveRequest
{
    public int Id { get; set; }

    public int EmployeeId { get; set; }

    public Employee Employee { get; set; } = null!;

    public DateOnly StartDate { get; set; }

    public DateOnly EndDate { get; set; }

    public LeaveType Type { get; set; }

    public LeaveStatus Status { get; set; }

    public string? Reason { get; set; }

    public int? DecidedByUserId { get; set; }

    public DateTime? DecidedAtUtc { get; set; }

    public DateTime CreatedAtUtc { get; set; }
}