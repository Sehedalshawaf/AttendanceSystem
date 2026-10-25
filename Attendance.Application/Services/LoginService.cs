using Attendance.Application.DTOs;
using Attendance.Application.Interfaces;
using Attendance.Domain.Entities;

namespace Attendance.Application.Services;

public class LoginService
{
    private readonly IUserRepository _userRepository;
    private readonly IPasswordHasher _passwordHasher;
    private readonly IJwtTokenService _jwtTokenService;
    private readonly IRefreshTokenService _refreshTokenService;
    private readonly IRefreshTokenRepository _refreshTokenRepository;

    public LoginService(
        IUserRepository userRepository,
        IPasswordHasher passwordHasher,
        IJwtTokenService jwtTokenService,
        IRefreshTokenService refreshTokenService,
        IRefreshTokenRepository refreshTokenRepository)
    {
        _userRepository = userRepository;
        _passwordHasher = passwordHasher;
        _jwtTokenService = jwtTokenService;
        _refreshTokenService = refreshTokenService;
        _refreshTokenRepository = refreshTokenRepository;
    }

    public async Task<LoginResponse?> LoginAsync(LoginRequest request)
    {
        var user = await _userRepository.GetByEmailAsync(request.Email);

        if (user == null || !user.IsActive)
            return null;

        if (!_passwordHasher.Verify(user.PasswordHash, request.Password))
            return null;

        int? employeeId = user.Role.ToString() == "Employee"
            ? user.Employee?.Id
            : null;

        var accessToken = _jwtTokenService.GenerateAccessToken(
            user.Id,
            user.Role.ToString(),
            employeeId);

        var refreshToken = _refreshTokenService.GenerateToken();

        await _refreshTokenRepository.AddAsync(new RefreshToken
        {
            UserId = user.Id,
            TokenHash = _refreshTokenService.HashToken(refreshToken),
            ExpiresAtUtc = DateTime.UtcNow.AddDays(
                _refreshTokenService.RefreshTokenLifetimeDays)
        });

        await _refreshTokenRepository.SaveChangesAsync();

        return new LoginResponse
        {
            AccessToken = accessToken,
            RefreshToken = refreshToken,
            ExpiresIn = _jwtTokenService.AccessTokenLifetimeSeconds
        };
    }
}