
using Attendance.Application.Reports;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Attendance.Api.Controllers;

[ApiController]
[Route("admin/reports")]
[Authorize(Roles = "Admin")]
public class AdminMissingAttendanceReportController : ControllerBase
{
    private readonly MissingAttendanceReportService _reportService;

    public AdminMissingAttendanceReportController(
        MissingAttendanceReportService reportService)
    {
        _reportService = reportService;
    }

    [HttpGet("missing")]
    public async Task<IActionResult> GetMissingAttendanceReport(
        [FromQuery] string? employeeIds,
        [FromQuery] DateOnly? from,
        [FromQuery] DateOnly? to)
    {
        if (!from.HasValue || !to.HasValue)
{
    return Problem(
        statusCode: StatusCodes.Status400BadRequest,
        title: "Missing date parameters",
        detail: "from ve to tarihleri zorunludur.");
}

        List<int>? parsedEmployeeIds = null;

        if (!string.IsNullOrWhiteSpace(employeeIds))
        {
            var parts = employeeIds.Split(',');

            if (parts.Any(part =>
    !int.TryParse(part.Trim(), out var id) || id <= 0))
{
    return Problem(
        statusCode: StatusCodes.Status400BadRequest,
        title: "Invalid employee IDs",
        detail: "employeeIds geçersiz.");
}

            parsedEmployeeIds = parts
                .Select(part => int.Parse(part.Trim()))
                .Distinct()
                .ToList();
        }

        try
        {
            var report = await _reportService.GenerateAsync(
                parsedEmployeeIds,
                from.Value,
                to.Value);

            return Ok(report);
        }
        catch (ArgumentException ex)
{
    return Problem(
        statusCode: StatusCodes.Status400BadRequest,
        title: "Invalid missing attendance report request",
        detail: ex.Message);
}
    }
}
