
namespace Attendance.Domain.Entities;

public class Employee
{
    public int Id { get; set; }

    public int UserId { get; set; }

    public User User { get; set; } = null!;

    public string FirstName { get; set; } = string.Empty;

    public string LastName { get; set; } = string.Empty;

    public string Code { get; set; } = string.Empty;

    public decimal RequiredHoursPerDay { get; set; }

    public int AnnualVacationDays { get; set; }

    public DateTime HireDate { get; set; }

    public bool IsActive { get; set; } = true;

    public DateTime? DeactivatedAtUtc { get; set; }
}
