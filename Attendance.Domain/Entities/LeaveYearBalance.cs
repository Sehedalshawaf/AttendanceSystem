namespace Attendance.Domain.Entities;

public class LeaveYearBalance
{
    public int EmployeeId { get; set; }

    public Employee Employee { get; set; } = null!;

    public int Year { get; set; }

    public int Entitlement { get; set; }

    public int CarriedIn { get; set; }

    public int ManualAdjustment { get; set; } = 0;

    public DateTime CreatedAtUtc { get; set; }
}