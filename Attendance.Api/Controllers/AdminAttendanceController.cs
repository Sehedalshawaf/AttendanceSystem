using System.Security.Claims;
using Attendance.Application.DTOs;
using Attendance.Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Attendance.Api.Controllers;

[ApiController]
[Route("admin/attendance")]
[Authorize(Roles = "Admin")]
public class AdminAttendanceController : ControllerBase
{
    private readonly AdminAttendanceService _attendanceService;

    public AdminAttendanceController(AdminAttendanceService attendanceService)
    {
        _attendanceService = attendanceService;
    }

    [HttpPost]
    public async Task<IActionResult> Create(
        [FromBody] CreateAdminAttendanceRequest request)
    {
        if (!TryGetAdminUserId(out var adminUserId))
            return Unauthorized();

        var result = await _attendanceService.CreateAsync(request, adminUserId);

        if (result.ErrorCode == "attendance.employee-not-found")
            return NotFound(new { code = result.ErrorCode });

        if (result.ErrorCode == "attendance.record-already-exists")
            return Conflict(new { code = result.ErrorCode });

        if (result.ErrorCode != null)
            return BadRequest(new { code = result.ErrorCode });

        return StatusCode(StatusCodes.Status201Created, result.Record);
    }

    [HttpPost("{id:int}/correct")]
    public async Task<IActionResult> Correct(
        int id,
        [FromBody] CorrectAttendanceRequest request)
    {
        if (!TryGetAdminUserId(out var adminUserId))
            return Unauthorized();

        var result = await _attendanceService.CorrectAsync(
            id,
            request,
            adminUserId);

        if (result.ErrorCode == "attendance.record-not-found")
            return NotFound(new { code = result.ErrorCode });

        if (result.ErrorCode != null)
            return BadRequest(new { code = result.ErrorCode });

        return Ok(result.Record);
    }

    [HttpGet]
    public async Task<IActionResult> Get(
        [FromQuery] int? employeeId,
        [FromQuery] DateOnly? from,
        [FromQuery] DateOnly? to)
    {
        if (from.HasValue && to.HasValue && from.Value > to.Value)
            return BadRequest(new { code = "attendance.invalid-date-range" });

        var records = await _attendanceService.GetAsync(employeeId, from, to);
        return Ok(records);
    }

    private bool TryGetAdminUserId(out int userId)
    {
        return int.TryParse(
            User.FindFirstValue("sub"),
            out userId);
    }
}
