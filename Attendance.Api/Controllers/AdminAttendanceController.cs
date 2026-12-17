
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

        var result = await _attendanceService.CreateAsync(
            request,
            adminUserId);

        if (result.ErrorCode == "attendance.invalid-check-in")
{
    return CreateProblemResult(
        result.ErrorCode,
        StatusCodes.Status400BadRequest,
        "The check-in time is invalid.");
}

if (result.ErrorCode == "attendance.invalid-time-range")
{
    return CreateProblemResult(
        result.ErrorCode,
        StatusCodes.Status400BadRequest,
        "The check-out time cannot be earlier than the check-in time.");
}

        if (result.ErrorCode == "attendance.employee-not-found")
        {
            return CreateProblemResult(
                result.ErrorCode,
                StatusCodes.Status404NotFound,
                "The specified employee was not found.");
        }

        if (result.ErrorCode == "attendance.record-already-exists")
        {
            return CreateProblemResult(
                result.ErrorCode,
                StatusCodes.Status409Conflict,
                "An attendance record already exists for this employee and date.");
        }

        if (result.ErrorCode != null)
        {
            return CreateProblemResult(
                result.ErrorCode,
                StatusCodes.Status400BadRequest,
                "The attendance record could not be created.");
        }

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

        if (result.ErrorCode == "attendance.invalid-check-in")
{
    return CreateProblemResult(
        result.ErrorCode,
        StatusCodes.Status400BadRequest,
        "The check-in time is invalid.");
}

if (result.ErrorCode == "attendance.invalid-time-range")
{
    return CreateProblemResult(
        result.ErrorCode,
        StatusCodes.Status400BadRequest,
        "The check-out time cannot be earlier than the check-in time.");
}

        if (result.ErrorCode == "attendance.record-not-found")
        {
            return CreateProblemResult(
                result.ErrorCode,
                StatusCodes.Status404NotFound,
                "The attendance record was not found.");
        }

        if (result.ErrorCode != null)
        {
            return CreateProblemResult(
                result.ErrorCode,
                StatusCodes.Status400BadRequest,
                "The attendance record could not be corrected.");
        }

        return Ok(result.Record);
    }

    [HttpGet]
    public async Task<IActionResult> Get(
        [FromQuery] int? employeeId,
        [FromQuery] DateOnly? from,
        [FromQuery] DateOnly? to,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 10)
    {
        if (page < 1)
        {
            return BadRequest(new ValidationProblemDetails(
    new Dictionary<string, string[]>
    {
        ["page"] = ["Page must be greater than zero."]
    }));
        }

        if (pageSize < 1)
        {
            return BadRequest(new ValidationProblemDetails(
    new Dictionary<string, string[]>
    {
        ["pageSize"] = ["PageSize must be greater than zero."]
    }));
        }

        if (from.HasValue && to.HasValue && from.Value > to.Value)
        {
            return CreateProblemResult(
                "attendance.invalid-date-range",
                StatusCodes.Status400BadRequest,
                "The start date cannot be later than the end date.");
        }

        pageSize = Math.Min(pageSize, 100);

        var (items, totalCount) = await _attendanceService.GetPagedAsync(
            employeeId,
            from,
            to,
            page,
            pageSize);

        return Ok(new
        {
            items,
            page,
            pageSize,
            total = totalCount
        });
    }

    private ObjectResult CreateProblemResult(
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

        return new ObjectResult(problem)
        {
            StatusCode = statusCode,
            ContentTypes = { "application/problem+json" }
        };
    }

    private bool TryGetAdminUserId(out int userId)
    {
        return int.TryParse(
            User.FindFirstValue("sub"),
            out userId);
    }
}
