using Attendance.Application.DTOs;
using Attendance.Application.Interfaces;
using Attendance.Domain.Entities;

namespace Attendance.Application.Services;

public class RefreshTokenManager
{
    private readonly IRefreshTokenRepository _repository;
    private readonly IRefreshTokenService _refreshTokenService;
    private readonly IJwtTokenService _jwtTokenService;

    public RefreshTokenManager(
        IRefreshTokenRepository repository,
        IRefreshTokenService refreshTokenService,
        IJwtTokenService jwtTokenService)
    {
        _repository = repository;
        _refreshTokenService = refreshTokenService;
        _jwtTokenService = jwtTokenService;
    }

    public async Task<LoginResponse?> RefreshAsync(RefreshRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.RefreshToken))
            return null;

        var tokenHash = _refreshTokenService.HashToken(request.RefreshToken);
        var existingToken = await _repository.GetByTokenHashAsync(tokenHash);

        if (existingToken == null ||
            existingToken.RevokedAtUtc != null ||
            existingToken.ExpiresAtUtc <= DateTime.UtcNow ||
            !existingToken.User.IsActive)
        {
            return null;
        }

        var user = existingToken.User;
        var now = DateTime.UtcNow;

        existingToken.RevokedAtUtc = now;

        var newRefreshToken = _refreshTokenService.GenerateToken();

        await _repository.AddAsync(new RefreshToken
        {
            UserId = user.Id,
            TokenHash = _refreshTokenService.HashToken(newRefreshToken),
            ExpiresAtUtc = now.AddDays(
                _refreshTokenService.RefreshTokenLifetimeDays)
        });

        await _repository.SaveChangesAsync();

        int? employeeId = user.Role.ToString() == "Employee"
            ? user.Employee?.Id
            : null;

        var accessToken = _jwtTokenService.GenerateAccessToken(
            user.Id,
            user.Role.ToString(),
            employeeId);

        return new LoginResponse
        {
            AccessToken = accessToken,
            RefreshToken = newRefreshToken,
            ExpiresIn = _jwtTokenService.AccessTokenLifetimeSeconds
        };
    }
}