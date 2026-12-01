
using Attendance.Application.DTOs;
using Attendance.Application.Services;
using Microsoft.AspNetCore.Authorization;
using Attendance.Application.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace Attendance.Api.Controllers;

[ApiController]
[Route("admin/holidays")]
[Authorize(Roles = "Admin")]
public class AdminHolidaysController : ControllerBase
{
    private readonly HolidayService _holidayService;
private readonly IAppSettingRepository _appSettingRepository;

public AdminHolidaysController(
    HolidayService holidayService,
    IAppSettingRepository appSettingRepository)
{
    _holidayService = holidayService;
    _appSettingRepository = appSettingRepository;
}

    [HttpGet]
    public async Task<IActionResult> GetByYear([FromQuery] int year)
    {
        if (year < 1 || year > 9999)
            return BadRequest("Invalid year.");

        var holidays = await _holidayService.GetHolidaysByYearAsync(year);

        return Ok(holidays.Select(h => new
        {
            h.Id,
            h.Date,
            h.Name,
            h.IsHalfDay,
            h.Source
        }));
    }

    [HttpPost]
    public async Task<IActionResult> Create(
        [FromBody] CreateHolidayRequest request)
    {
        var userIdClaim = User.FindFirst("sub")?.Value;

        if (!int.TryParse(userIdClaim, out var userId))
            return Unauthorized();

        try
        {
            var holiday = await _holidayService.CreateHolidayAsync(
                request.Date,
                request.Name,
                request.IsHalfDay,
                userId);

            return Created($"/admin/holidays/{holiday.Id}", new
            {
                holiday.Id,
                holiday.Date,
                holiday.Name,
                holiday.IsHalfDay,
                holiday.Source
            });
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

    [HttpPost("import")]
    public async Task<IActionResult> Import(
        [FromBody] List<CreateHolidayRequest> requests)
    {
        var userIdClaim = User.FindFirst("sub")?.Value;

        if (!int.TryParse(userIdClaim, out var userId))
            return Unauthorized();

        try
        {
            var holidays = await _holidayService.ImportHolidaysAsync(
                requests,
                userId);

            return Ok(holidays.Select(h => new
            {
                h.Id,
                h.Date,
                h.Name,
                h.IsHalfDay,
                h.Source
            }));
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

    [HttpPost("generate")]
public async Task<IActionResult> Generate(
    [FromQuery] int year,
    [FromQuery] bool force = false)
{
    if (year < 1 || year > 9999)
        return BadRequest("Invalid year.");

    var userIdClaim = User.FindFirst("sub")?.Value;

    if (!int.TryParse(userIdClaim, out var userId))
        return Unauthorized();

    var adjustmentValue =
        await _appSettingRepository.GetValueAsync("HijriAdjustment");

    if (!int.TryParse(adjustmentValue, out var hijriAdjustment) ||
        hijriAdjustment < -2 ||
        hijriAdjustment > 2)
    {
        return StatusCode(
            StatusCodes.Status500InternalServerError,
            "HijriAdjustment setting is missing or invalid.");
    }

    try
    {
        var holidays = await _holidayService.GenerateHolidaysAsync(
            year,
            force,
            hijriAdjustment,
            userId);

        return Ok(holidays.Select(h => new
        {
            h.Id,
            h.Date,
            h.Name,
            h.IsHalfDay,
            h.Source
        }));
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

    [HttpPatch("{id}")]
    public async Task<IActionResult> Update(
        int id,
        [FromBody] UpdateHolidayRequest request)
    {
        try
        {
            var holiday = await _holidayService.UpdateHolidayAsync(
                id,
                request.Date,
                request.Name,
                request.IsHalfDay);

            if (holiday == null)
                return NotFound();

            return Ok(new
            {
                holiday.Id,
                holiday.Date,
                holiday.Name,
                holiday.IsHalfDay,
                holiday.Source
            });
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

    [HttpDelete("{id}")]
    public async Task<IActionResult> Delete(int id)
    {
        var deleted = await _holidayService.DeleteHolidayAsync(id);

        if (!deleted)
            return NotFound();

        return NoContent();
    }
}
