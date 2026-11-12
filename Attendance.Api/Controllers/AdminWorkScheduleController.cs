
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
    public async Task<IActionResult> Get()
    {
        var history = await _workDayScheduleService.GetAllAsync();

        var today = await _companyTimeZoneService.GetCompanyDateAsync();

        var current = history
            .Where(v => v.EffectiveFrom <= today)
            .OrderByDescending(v => v.EffectiveFrom)
            .FirstOrDefault();

        return Ok(new WorkDayScheduleHistoryResponse
        {
            Current = current == null ? null : MapResponse(current),
            History = history.Select(MapResponse).ToList()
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
                request.EffectiveFrom,
                request.Days,
                userId);

            return Created(
                "/admin/work-schedule",
                MapResponse(version));
        }
        catch (ArgumentException ex)
        {
            return BadRequest(ex.Message);
        }
        catch (InvalidOperationException ex)
        {
            return Conflict(ex.Message);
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
