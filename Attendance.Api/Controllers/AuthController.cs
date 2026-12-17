using Attendance.Application.DTOs;
using Attendance.Application.Services;
using Attendance.Application.Interfaces;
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

    private readonly IEmployeeRepository _employeeRepository;

    private readonly ILeaveBalanceService _leaveBalanceService;
    private readonly CompanyTimeZoneService _companyTimeZoneService;


   public AuthController(
    LoginService loginService,
    RefreshTokenManager refreshTokenManager,
    LogoutManager logoutManager,
    ChangePasswordManager changePasswordManager,
    IEmployeeRepository employeeRepository,
    ILeaveBalanceService leaveBalanceService,
    CompanyTimeZoneService companyTimeZoneService)
{
    _loginService = loginService;
    _refreshTokenManager = refreshTokenManager;
    _logoutManager = logoutManager;
    _changePasswordManager = changePasswordManager;
    _employeeRepository = employeeRepository;
    _leaveBalanceService = leaveBalanceService;
    _companyTimeZoneService = companyTimeZoneService;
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
{
    return Problem(
        statusCode: StatusCodes.Status400BadRequest,
        title: "Password change failed",
        detail: "Eski şifre hatalı veya işlem geçersiz.");
}

    return NoContent();
}

[Authorize(Roles = "Employee")]
[HttpGet("/me")]
public async Task<IActionResult> Me()
{
    var empIdClaim = User.FindFirst("emp_id")?.Value;

    if (!int.TryParse(empIdClaim, out var employeeId))
        return Unauthorized();

    var employee = await _employeeRepository.GetByIdAsync(employeeId);

    if (employee == null)
{
    return Problem(
        statusCode: StatusCodes.Status404NotFound,
        title: "Employee not found",
        detail: "The employee associated with the current user was not found.");
}

    var companyDate = await _companyTimeZoneService.GetCompanyDateAsync();

    var vacationBalance = await _leaveBalanceService.GetBalanceAsync(
        employeeId,
        companyDate.Year);

    return Ok(new
    {
        employee.FirstName,
        employee.LastName,
        employee.Code,
        employee.RequiredHoursPerDay,
        VacationBalance = vacationBalance
    });
}
}