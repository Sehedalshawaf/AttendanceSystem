using System.Security.Cryptography;
using System.Text;
using Attendance.Application.Interfaces;
using Microsoft.Extensions.Configuration;

namespace Attendance.Infrastructure.Security;

public class RefreshTokenService : IRefreshTokenService
{
    private readonly IConfiguration _configuration;

    public RefreshTokenService(IConfiguration configuration)
    {
        _configuration = configuration;
    }

    public int RefreshTokenLifetimeDays =>
        int.Parse(_configuration["Jwt:RefreshTokenDays"] ?? "14");

    public string GenerateToken()
    {
        var randomBytes = RandomNumberGenerator.GetBytes(64);

        return Convert.ToBase64String(randomBytes);
    }

    public string HashToken(string token)
    {
        var hashBytes = SHA256.HashData(
            Encoding.UTF8.GetBytes(token));

        return Convert.ToHexString(hashBytes);
    }
}