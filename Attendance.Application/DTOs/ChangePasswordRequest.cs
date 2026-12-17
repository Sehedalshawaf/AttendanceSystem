using System.ComponentModel.DataAnnotations;

namespace Attendance.Application.DTOs;

public class ChangePasswordRequest
{
    [Required]
    public string OldPassword { get; set; } = string.Empty;

    [Required]
    public string NewPassword { get; set; } = string.Empty;
}