namespace Attendance.Domain.Entities;

public class LeaveBalanceAudit
{
    public int Id { get; set; }

    public int EmployeeId { get; set; }

    public int Year { get; set; }

    public int DeltaBefore { get; set; }

    public int DeltaAfter { get; set; }

    public int ChangedByUserId { get; set; }

    public DateTime ChangedAtUtc { get; set; }

    public string Reason { get; set; } = string.Empty;
}