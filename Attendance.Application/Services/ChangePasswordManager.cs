
using Attendance.Application.DTOs;
using Attendance.Application.Interfaces;

namespace Attendance.Application.Services;

public class ChangePasswordManager
{
    private readonly IUserRepository _userRepository;
    private readonly IPasswordHasher _passwordHasher;
    private readonly IRefreshTokenRepository _refreshTokenRepository;
    private readonly IAuthTransaction _authTransaction;

    public ChangePasswordManager(
        IUserRepository userRepository,
        IPasswordHasher passwordHasher,
        IRefreshTokenRepository refreshTokenRepository,
        IAuthTransaction authTransaction)
    {
        _userRepository = userRepository;
        _passwordHasher = passwordHasher;
        _refreshTokenRepository = refreshTokenRepository;
        _authTransaction = authTransaction;
    }

    public async Task<bool> ChangePasswordAsync(
        int userId,
        ChangePasswordRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.OldPassword) ||
            string.IsNullOrWhiteSpace(request.NewPassword))
        {
            return false;
        }

        var user = await _userRepository.GetByIdAsync(userId);

        if (user == null || !user.IsActive)
            return false;

        if (!_passwordHasher.Verify(
            user.PasswordHash, request.OldPassword))
        {
            return false;
        }

        user.PasswordHash = _passwordHasher.Hash(request.NewPassword);
        user.UpdatedAtUtc = DateTime.UtcNow;

        await _authTransaction.ExecuteAsync(async () =>
        {
            await _userRepository.SaveChangesAsync();

            await _refreshTokenRepository.RevokeAllByUserIdAsync(
                userId,
                DateTime.UtcNow);
        });

        return true;
    }
}
