
using System.ComponentModel.DataAnnotations;

namespace Attendance.Application.DTOs;

public class CreateEmployeeRequest
{
    [Required]
    public string FirstName { get; set; } = string.Empty;

    [Required]
    public string LastName { get; set; } = string.Empty;

    [Required]
    [EmailAddress]
    public string Email { get; set; } = string.Empty;

    [Required]
    public string Password { get; set; } = string.Empty;

    public decimal RequiredHoursPerDay { get; set; }

    public int AnnualVacationDays { get; set; }

    public DateTime HireDate { get; set; }
}
