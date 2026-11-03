namespace Attendance.Application.DTOs;

public class CreateEmployeeRequest
{
    public string FirstName { get; set; } = string.Empty;

    public string LastName { get; set; } = string.Empty;

    public string Email { get; set; } = string.Empty;

    public string Password { get; set; } = string.Empty;

    public decimal RequiredHoursPerDay { get; set; }

    public int AnnualVacationDays { get; set; }

    public DateTime HireDate { get; set; }
}