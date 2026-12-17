using System.ComponentModel.DataAnnotations;

namespace Attendance.Application.DTOs;

public class UpdateEmployeeRequest
{
    [MinLength(1)]
    public string? FirstName { get; set; }

    [MinLength(1)]
    public string? LastName { get; set; }

    public decimal? RequiredHoursPerDay { get; set; }

    public int? AnnualVacationDays { get; set; }

    public DateTime? HireDate { get; set; }
}