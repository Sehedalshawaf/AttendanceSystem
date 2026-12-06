
using Attendance.Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Caching.Memory;

namespace Attendance.Api.Controllers;

[ApiController]
[Route("me")]
[Authorize(Roles = "Employee")]
public class AttendanceController : ControllerBase
{
    private readonly AttendanceService _attendanceService;
    private readonly IMemoryCache _cache;

    public AttendanceController(
        AttendanceService attendanceService,
        IMemoryCache cache)
    {
        _attendanceService = attendanceService;
        _cache = cache;
    }

    [HttpPost("check-in")]
    public async Task<IActionResult> CheckIn()
    {
        var employeeIdClaim = User.FindFirst("emp_id")?.Value;

        if (!int.TryParse(employeeIdClaim, out var employeeId))
            return Unauthorized();

        var idempotencyKey = Request.Headers["Idempotency-Key"].FirstOrDefault();

        var cacheKey = string.IsNullOrWhiteSpace(idempotencyKey)
            ? null
            : $"check-in:{employeeId}:{idempotencyKey}";

        if (cacheKey != null &&
            _cache.TryGetValue(cacheKey, out CachedCheckIn? cached))
        {
            return StatusCode(cached!.StatusCode, cached.Body);
        }

        var result = await _attendanceService.CheckInAsync(employeeId);

        int statusCode;
        object? responseBody;

        if (result.ErrorCode == "check-in.outside-window")
        {
            statusCode = StatusCodes.Status422UnprocessableEntity;
            responseBody = new { code = result.ErrorCode };
        }
        else if (result.ErrorCode == "check-in.duplicate")
        {
            statusCode = StatusCodes.Status409Conflict;
            responseBody = new { code = result.ErrorCode };
        }
        else
        {
            statusCode = StatusCodes.Status200OK;
            responseBody = result.Record;
        }

        if (cacheKey != null)
        {
            _cache.Set(
                cacheKey,
                new CachedCheckIn(statusCode, responseBody),
                TimeSpan.FromMinutes(5));
        }

        return StatusCode(statusCode, responseBody);
    }


    [HttpPost("check-out")]
    public async Task<IActionResult> CheckOut()
    {
        var employeeIdClaim = User.FindFirst("emp_id")?.Value;

        if (!int.TryParse(employeeIdClaim, out var employeeId))
            return Unauthorized();

        var result = await _attendanceService.CheckOutAsync(employeeId);

        if (result.ErrorCode == "check-out.no-check-in")
        {
            return Conflict(new
            {
                code = result.ErrorCode
            });
        }

        return Ok(result.Record);
    }


    [HttpGet("attendance")]
    public async Task<IActionResult> GetAttendance(
        [FromQuery] DateOnly from,
        [FromQuery] DateOnly to)
    {
        var employeeIdClaim = User.FindFirst("emp_id")?.Value;

        if (!int.TryParse(employeeIdClaim, out var employeeId))
            return Unauthorized();

        if (from > to)
        {
            return BadRequest(new
            {
                code = "attendance.invalid-date-range"
            });
        }

        var records = await _attendanceService.GetAttendanceAsync(
            employeeId,
            from,
            to);

        return Ok(records);
    }



    private sealed record CachedCheckIn(
        int StatusCode,
        object? Body);
}
