using System.ComponentModel.DataAnnotations;

namespace Attendance.Application.DTOs;

public class ResetEmployeePasswordRequest
{
    [Required]
    public string NewPassword { get; set; } = string.Empty;
}