using Attendance.Application.Interfaces;

namespace Attendance.Application.Services;

public class LogoutManager
{
    private readonly IRefreshTokenRepository _repository;
    private readonly IRefreshTokenService _refreshTokenService;

    public LogoutManager(
        IRefreshTokenRepository repository,
        IRefreshTokenService refreshTokenService)
    {
        _repository = repository;
        _refreshTokenService = refreshTokenService;
    }

    public async Task<bool> LogoutAsync(int userId, string refreshToken)
    {
        if (string.IsNullOrWhiteSpace(refreshToken))
            return false;

        var tokenHash = _refreshTokenService.HashToken(refreshToken);
        var existingToken = await _repository.GetByTokenHashAsync(tokenHash);

        if (existingToken == null ||
            existingToken.UserId != userId ||
            existingToken.RevokedAtUtc != null ||
            existingToken.ExpiresAtUtc <= DateTime.UtcNow)
        {
            return false;
        }

        existingToken.RevokedAtUtc = DateTime.UtcNow;

        await _repository.SaveChangesAsync();

        return true;
    }
}