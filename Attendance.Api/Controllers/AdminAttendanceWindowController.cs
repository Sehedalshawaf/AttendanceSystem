
using Attendance.Application.Services;
using Attendance.Domain.Entities;
using Attendance.Api.DTOs;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Attendance.Api.Controllers;

[ApiController]
[Route("admin/attendance-window")]
[Authorize(Roles = "Admin")]
public class AdminAttendanceWindowController : ControllerBase
{
    private readonly AttendanceWindowService _service;
    private readonly CompanyTimeZoneService _companyTimeZoneService;

    public AdminAttendanceWindowController(
    AttendanceWindowService service,
    CompanyTimeZoneService companyTimeZoneService)
{
    _service = service;
    _companyTimeZoneService = companyTimeZoneService;
}

    [HttpGet]
public async Task<IActionResult> GetAll()
{
    var history = await _service.GetAllAsync();

    var today = await _companyTimeZoneService.GetCompanyDateAsync();

    var current = history
        .Where(v => v.EffectiveFrom <= today)
        .OrderByDescending(v => v.EffectiveFrom)
        .FirstOrDefault();

    return Ok(new AttendanceWindowHistoryResponse
    {
        Current = current == null ? null : MapResponse(current),
        History = history.Select(MapResponse).ToList()
    });
}
   

    [HttpPost]
public async Task<IActionResult> Create(
    [FromBody] AttendanceWindowVersion version)
{
    try
    {
        await _service.CreateAsync(version);

        return StatusCode(201, new
        {
            message = "Attendance window başarıyla oluşturuldu."
        });
    }
    catch (ArgumentException ex)
    {
        return BadRequest(new { message = ex.Message });
    }
    catch (InvalidOperationException ex)
    {
        return Conflict(new { message = ex.Message });
    }
}
private static AttendanceWindowResponse MapResponse(
    AttendanceWindowVersion version)
{
    return new AttendanceWindowResponse
    {
        Id = version.Id,
        EffectiveFrom = version.EffectiveFrom,
        DayAnchorLocalTime = version.DayAnchorLocalTime,
        StartLocalTime = version.StartLocalTime,
        EndLocalTime = version.EndLocalTime,
        CheckInOpensLocalTime = version.CheckInOpensLocalTime,
        CheckInClosesLocalTime = version.CheckInClosesLocalTime,
        GraceMinutes = version.GraceMinutes
    };
}
}
