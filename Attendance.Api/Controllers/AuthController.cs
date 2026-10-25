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

    public AuthController(LoginService loginService)
    {
        _loginService = loginService;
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