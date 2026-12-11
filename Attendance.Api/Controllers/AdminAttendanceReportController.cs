using Attendance.Application.Reports;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Attendance.Api.Controllers;

[ApiController]
[Route("admin/reports")]
[Authorize(Roles = "Admin")]
public class AdminAttendanceReportController : ControllerBase
{
    private readonly AttendanceReportService _reportService;

    public AdminAttendanceReportController(
        AttendanceReportService reportService)
    {
        _reportService = reportService;
    }

    [HttpGet("attendance")]
    public async Task<IActionResult> GetAttendanceReport(
        [FromQuery] string? employeeIds,
        [FromQuery] DateOnly? from,
        [FromQuery] DateOnly? to)
    {
        if (!from.HasValue || !to.HasValue)
        {
            return BadRequest(new
            {
                message = "from ve to tarihleri zorunludur."
            });
        }

        List<int>? parsedEmployeeIds = null;

        if (!string.IsNullOrWhiteSpace(employeeIds))
        {
            var parts = employeeIds.Split(',');

            if (parts.Any(part =>
                !int.TryParse(part.Trim(), out var id) || id <= 0))
            {
                return BadRequest(new
                {
                    message = "employeeIds geçersiz."
                });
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
            return BadRequest(new
            {
                message = ex.Message
            });
        }
    }
}