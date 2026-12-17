using System.ComponentModel.DataAnnotations;

namespace Attendance.Application.DTOs;

public class RefreshRequest
{
    [Required]
    public string RefreshToken { get; set; } = string.Empty;
}