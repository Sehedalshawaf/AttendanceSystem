using Attendance.Application.DTOs;
using Attendance.Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Attendance.Api.Controllers;

[ApiController]
[Route("auth")]
public class AuthController : ControllerBase
{
    private readonly LoginService _loginService;
    private readonly RefreshTokenManager _refreshTokenManager;

    private readonly LogoutManager _logoutManager;
    private readonly ChangePasswordManager _changePasswordManager;


   public AuthController(
    LoginService loginService,
    RefreshTokenManager refreshTokenManager,
    LogoutManager logoutManager,
    ChangePasswordManager changePasswordManager)
{
    _loginService = loginService;
    _refreshTokenManager = refreshTokenManager;
    _logoutManager = logoutManager;
    _changePasswordManager = changePasswordManager;
}


    [AllowAnonymous]
    [HttpPost("login")]
    public async Task<ActionResult<LoginResponse>> Login(
        [FromBody] LoginRequest request)
    {
        var result = await _loginService.LoginAsync(request);

        if (result == null)
            return Unauthorized();

        return Ok(result);
    }
    [AllowAnonymous]
[HttpPost("refresh")]
public async Task<ActionResult<LoginResponse>> Refresh(
    [FromBody] RefreshRequest request)
{
    var result = await _refreshTokenManager.RefreshAsync(request);

    if (result == null)
        return Unauthorized();

    return Ok(result);
}
[Authorize]
[HttpPost("logout")]
public async Task<IActionResult> Logout(
    [FromBody] LogoutRequest request)
{
    var userIdClaim = User.FindFirst("sub")?.Value;

    if (!int.TryParse(userIdClaim, out var userId))
        return Unauthorized();

    var success = await _logoutManager.LogoutAsync(
        userId,
        request.RefreshToken);

    if (!success)
        return Unauthorized();

    return NoContent();
}
[Authorize]
[HttpPost("change-password")]
public async Task<IActionResult> ChangePassword(
    [FromBody] ChangePasswordRequest request)
{
    var userIdClaim = User.FindFirst("sub")?.Value;

    if (!int.TryParse(userIdClaim, out var userId))
        return Unauthorized();

    var success = await _changePasswordManager.ChangePasswordAsync(
        userId,
        request);

    if (!success)
        return BadRequest("Eski şifre hatalı veya işlem geçersiz.");

    return NoContent();
}

    [Authorize]
    [HttpGet("/me")]
    public IActionResult Me()
    {
        var userId = User.FindFirst("sub")?.Value;
        var role = User.FindFirst("role")?.Value;
        var empId = User.FindFirst("emp_id")?.Value;

        return Ok(new
        {
            userId,
            role,
            empId
        });
    }
}