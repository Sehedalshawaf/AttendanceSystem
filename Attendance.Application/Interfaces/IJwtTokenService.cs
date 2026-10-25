namespace Attendance.Application.Interfaces;

public interface IJwtTokenService
{
    string GenerateAccessToken(
        int userId,
        string role,
        int? employeeId);

    int AccessTokenLifetimeSeconds { get; }
}