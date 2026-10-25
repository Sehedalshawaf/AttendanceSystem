using Attendance.Application.DTOs;
using Attendance.Application.Interfaces;

namespace Attendance.Application.Services;

public class LoginService
{
    private readonly IUserRepository _userRepository;
    private readonly IPasswordHasher _passwordHasher;
    private readonly IJwtTokenService _jwtTokenService;

    public LoginService(
        IUserRepository userRepository,
        IPasswordHasher passwordHasher,
        IJwtTokenService jwtTokenService)
    {
        _userRepository = userRepository;
        _passwordHasher = passwordHasher;
        _jwtTokenService = jwtTokenService;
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

        return new LoginResponse
        {
            AccessToken = accessToken,
            RefreshToken = null,
            ExpiresIn = _jwtTokenService.AccessTokenLifetimeSeconds
        };
    }
}