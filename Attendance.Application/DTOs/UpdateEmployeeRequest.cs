namespace Attendance.Application.DTOs;

public class UpdateEmployeeRequest
{
    public string? FirstName { get; set; }

    public string? LastName { get; set; }

    public decimal? RequiredHoursPerDay { get; set; }

    public int? AnnualVacationDays { get; set; }

    public DateTime? HireDate { get; set; }
}