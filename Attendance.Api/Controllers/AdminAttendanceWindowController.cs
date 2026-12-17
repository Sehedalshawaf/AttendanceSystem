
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
public async Task<IActionResult> GetAll(
    [FromQuery] int page = 1,
    [FromQuery] int pageSize = 10)
{
    if (page < 1 || pageSize < 1)
{
    return Problem(
        statusCode: StatusCodes.Status400BadRequest,
        title: "Invalid pagination parameters",
        detail: "Page and pageSize must be greater than zero.");
}

    pageSize = Math.Min(pageSize, 100);

    var today = await _companyTimeZoneService.GetCompanyDateAsync();

    var current = await _service.GetEffectiveWindowAsync(today);

    var (items, totalCount) = await _service.GetPagedAsync(
        page,
        pageSize);

    return Ok(new AttendanceWindowHistoryResponse
    {
        Current = current == null ? null : MapResponse(current),
        Items = items.Select(MapResponse).ToList(),
        Page = page,
        PageSize = pageSize,
        Total = totalCount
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
    return Problem(
        statusCode: StatusCodes.Status400BadRequest,
        title: "Invalid attendance window",
        detail: ex.Message);
}
    catch (InvalidOperationException ex)
{
    return Problem(
        statusCode: StatusCodes.Status409Conflict,
        title: "Attendance window conflict",
        detail: ex.Message);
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
