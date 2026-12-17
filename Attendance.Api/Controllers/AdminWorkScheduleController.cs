
using Attendance.Api.DTOs;
using Attendance.Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Attendance.Api.Controllers;

[ApiController]
[Route("admin/work-schedule")]
[Authorize(Roles = "Admin")]
public class AdminWorkScheduleController : ControllerBase
{
    private readonly WorkDayScheduleService _workDayScheduleService;
    private readonly CompanyTimeZoneService _companyTimeZoneService;

    public AdminWorkScheduleController(
        WorkDayScheduleService workDayScheduleService,
        CompanyTimeZoneService companyTimeZoneService)
    {
        _workDayScheduleService = workDayScheduleService;
        _companyTimeZoneService = companyTimeZoneService;
    }

    [HttpGet]
public async Task<IActionResult> Get(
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

    var current = await _workDayScheduleService
        .GetEffectiveScheduleAsync(today);

    var (items, totalCount) = await _workDayScheduleService
        .GetPagedAsync(page, pageSize);

    return Ok(new WorkDayScheduleHistoryResponse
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
        [FromBody] WorkDayScheduleRequest request)
    {
        var userIdClaim = User.FindFirst("sub")?.Value;

        if (!int.TryParse(userIdClaim, out var userId))
            return Unauthorized();

        try
        {
            var version = await _workDayScheduleService.CreateAsync(
                request.EffectiveFrom!.Value,
                request.Days,
                userId);

            return Created(
                "/admin/work-schedule",
                MapResponse(version));
        }
        catch (ArgumentException ex)
{
    return Problem(
        statusCode: StatusCodes.Status400BadRequest,
        title: "Invalid work schedule",
        detail: ex.Message);
}
        catch (InvalidOperationException ex)
{
    return Problem(
        statusCode: StatusCodes.Status409Conflict,
        title: "Work schedule conflict",
        detail: ex.Message);
}
    }

    private static WorkDayScheduleResponse MapResponse(
        Attendance.Domain.Entities.WorkDayScheduleVersion version)
    {
        return new WorkDayScheduleResponse
        {
            Id = version.Id,
            EffectiveFrom = version.EffectiveFrom,
            CreatedByUserId = version.CreatedByUserId,
            CreatedAtUtc = version.CreatedAtUtc,
            Days = version.Days
                .OrderBy(d => d.DayOfWeek)
                .Select(d => new WorkDayScheduleDayResponse
                {
                    DayOfWeek = d.DayOfWeek,
                    IsWorkDay = d.IsWorkDay
                })
                .ToList()
        };
    }
}
