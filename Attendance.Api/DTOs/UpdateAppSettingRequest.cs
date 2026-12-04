namespace Attendance.Api.DTOs;

public class UpdateAppSettingRequest
{
    public string Key { get; set; } = string.Empty;

    public string Value { get; set; } = string.Empty;
}