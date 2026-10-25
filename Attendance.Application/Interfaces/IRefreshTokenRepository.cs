using Attendance.Domain.Entities;

namespace Attendance.Application.Interfaces;

public interface IRefreshTokenRepository
{
    Task AddAsync(RefreshToken refreshToken);

    Task<RefreshToken?> GetByTokenHashAsync(string tokenHash);

    Task SaveChangesAsync();

    Task RevokeAllByUserIdAsync(int userId, DateTime revokedAtUtc);
}