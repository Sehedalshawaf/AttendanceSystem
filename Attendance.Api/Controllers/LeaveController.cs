using Attendance.Application.Leaves;
using Attendance.Application.Services;
using Attendance.Application.DTOs;
using Attendance.Domain.Enums;
using Attendance.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Attendance.Api.Controllers;
[ApiController]
public class LeaveController : ControllerBase
{
    private readonly LeaveService _leaveService;

    private readonly ILeaveBalanceService _leaveBalanceService;

    public LeaveController(
    LeaveService leaveService,
    ILeaveBalanceService leaveBalanceService)
{
    _leaveService = leaveService;
    _leaveBalanceService = leaveBalanceService;
}

    [Authorize(Roles = "Employee")]
    [HttpGet("/me/leaves")]
    public async Task<IActionResult> GetMyLeaves()
    {
        var employeeIdClaim = User.FindFirst("emp_id")?.Value;

        if (!int.TryParse(employeeIdClaim, out var employeeId))
            return Unauthorized();

        var result = await _leaveService.ListMineAsync(employeeId);

        return Ok(result);
    }

    [Authorize(Roles = "Employee")]
    [HttpPost("/me/leaves")]
    public async Task<IActionResult> CreateLeave(
        [FromBody] CreateLeaveRequest request)
    {
        var employeeIdClaim = User.FindFirst("emp_id")?.Value;

        if (!int.TryParse(employeeIdClaim, out var employeeId))
            return Unauthorized();

        var result = await _leaveService.CreateAsync(employeeId, request);

        if (!result.IsSuccess)
            return StatusCode(result.StatusCode, new { error = result.ErrorCode });

        return StatusCode(result.StatusCode, result.Value);
    }

    [Authorize(Roles = "Employee")]
    [HttpDelete("/me/leaves/{id:int}")]
    public async Task<IActionResult> CancelLeave(int id)
    {
        var employeeIdClaim = User.FindFirst("emp_id")?.Value;

        if (!int.TryParse(employeeIdClaim, out var employeeId))
            return Unauthorized();

        var result = await _leaveService.CancelAsync(employeeId, id);

        if (result == null)
            return NotFound();

        if (!result.IsSuccess)
            return StatusCode(result.StatusCode, new { error = result.ErrorCode });

        return Ok(result.Value);
    }

        [Authorize(Roles = "Admin")]
    [HttpGet("/admin/leaves")]
    public async Task<IActionResult> GetAllLeaves(
        [FromQuery] LeaveStatus? status,
        [FromQuery] int? employeeId)
    {
        var result = await _leaveService.ListAdminAsync(status, employeeId);

        return Ok(result);
    }

    [Authorize(Roles = "Admin")]
    [HttpPost("/admin/leaves/{id:int}/approve")]
    public async Task<IActionResult> ApproveLeave(int id)
    {
        var adminIdClaim = User.FindFirst("sub")?.Value;

        if (!int.TryParse(adminIdClaim, out var adminId))
            return Unauthorized();

        var result = await _leaveService.DecideAsync(id, adminId, true);

        if (result == null)
            return NotFound();

        if (!result.IsSuccess)
            return StatusCode(
                result.StatusCode,
                new { error = result.ErrorCode });

        return Ok(result.Value);
    }

    [Authorize(Roles = "Admin")]
    [HttpPost("/admin/leaves/{id:int}/reject")]
    public async Task<IActionResult> RejectLeave(int id)
    {
        var adminIdClaim = User.FindFirst("sub")?.Value;

        if (!int.TryParse(adminIdClaim, out var adminId))
            return Unauthorized();

        var result = await _leaveService.DecideAsync(id, adminId, false);

        if (result == null)
            return NotFound();

        if (!result.IsSuccess)
            return StatusCode(
                result.StatusCode,
                new { error = result.ErrorCode });

        return Ok(result.Value);
    }

        [Authorize(Roles = "Admin")]
    [HttpPost("/admin/employees/{id:int}/leave-balance/adjust")]
    public async Task<IActionResult> AdjustLeaveBalance(
        int id,
        [FromBody] AdjustLeaveBalanceRequest request)
    {
        var adminIdClaim = User.FindFirst("sub")?.Value;

        if (!int.TryParse(adminIdClaim, out var adminId))
            return Unauthorized();

        if (!ModelState.IsValid)
            return BadRequest(ModelState);

        if (string.IsNullOrWhiteSpace(request.Reason))
            return BadRequest("Reason is required.");

        var balance = await _leaveBalanceService.AdjustAsync(
            id,
            request.Year,
            request.Delta,
            adminId,
            request.Reason);

        return Ok(new
        {
            EmployeeId = id,
            request.Year,
            Balance = balance
        });
    }
}