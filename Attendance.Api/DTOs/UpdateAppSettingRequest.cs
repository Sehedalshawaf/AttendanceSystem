using System.ComponentModel.DataAnnotations;

namespace Attendance.Api.DTOs;

public class UpdateAppSettingRequest
{
    [Required]
    [StringLength(100)]
    public string Key { get; set; } = string.Empty;

    [Required]
    [StringLength(500)]
    public string Value { get; set; } = string.Empty;
}