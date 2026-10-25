namespace Attendance.Application.DTOs;

public class LoginResponse
{
    public string AccessToken { get; set; } = string.Empty;

    public string? RefreshToken { get; set; }

    public int ExpiresIn { get; set; }
}