namespace Attendance.Domain.Entities;

public class AttendanceRecordAudit
{
    public int Id { get; set; }

    public int RecordId { get; set; }

    public AttendanceRecord Record { get; set; } = null!;

    public int ChangedByUserId { get; set; }

    public User ChangedByUser { get; set; } = null!;

    public DateTime ChangedAtUtc { get; set; }

    public string? OldJson { get; set; }

    public string NewJson { get; set; } = string.Empty;
}
