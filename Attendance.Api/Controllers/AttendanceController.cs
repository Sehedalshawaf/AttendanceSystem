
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
            if (cached!.Body is ProblemDetails problem)
                return CreateProblemResult(problem);

            return StatusCode(cached.StatusCode, cached.Body);
        }

        var result = await _attendanceService.CheckInAsync(employeeId);

        int statusCode;
        object? responseBody;

        if (result.ErrorCode == "check-in.outside-window")
        {
            statusCode = StatusCodes.Status422UnprocessableEntity;
            responseBody = CreateProblemDetails(
                result.ErrorCode,
                statusCode,
                "Check-in is outside the allowed attendance window.");
        }
        else if (result.ErrorCode == "check-in.duplicate")
        {
            statusCode = StatusCodes.Status409Conflict;
            responseBody = CreateProblemDetails(
                result.ErrorCode,
                statusCode,
                "A check-in record already exists for this attendance day.");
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

        if (responseBody is ProblemDetails problemDetails)
            return CreateProblemResult(problemDetails);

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
            return CreateProblemResult(
                CreateProblemDetails(
                    result.ErrorCode,
                    StatusCodes.Status409Conflict,
                    "No open check-in record was found."));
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
            return CreateProblemResult(
                CreateProblemDetails(
                    "attendance.invalid-date-range",
                    StatusCodes.Status400BadRequest,
                    "The start date cannot be later than the end date."));
        }

        var records = await _attendanceService.GetAttendanceAsync(
            employeeId,
            from,
            to);

        return Ok(records);
    }

    private static ProblemDetails CreateProblemDetails(
        string code,
        int statusCode,
        string detail)
    {
        var problem = new ProblemDetails
        {
            Type = $"urn:attendance:error:{code}",
            Title = "Request failed",
            Status = statusCode,
            Detail = detail
        };

        problem.Extensions["code"] = code;

        return problem;
    }

    private ObjectResult CreateProblemResult(ProblemDetails problem)
    {
        return new ObjectResult(problem)
        {
            StatusCode = problem.Status,
            ContentTypes = { "application/problem+json" }
        };
    }

    private sealed record CachedCheckIn(
        int StatusCode,
        object? Body);
}
