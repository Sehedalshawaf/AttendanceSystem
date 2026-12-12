
using Attendance.Application.Reports;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Attendance.Api.Controllers;

[ApiController]
[Route("admin/reports")]
[Authorize(Roles = "Admin")]
public class AdminOvertimeReportController : ControllerBase
{
    private readonly OvertimeReportService _reportService;

    public AdminOvertimeReportController(
        OvertimeReportService reportService)
    {
        _reportService = reportService;
    }

    [HttpGet("overtime")]
    public async Task<IActionResult> GetOvertimeReport(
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
