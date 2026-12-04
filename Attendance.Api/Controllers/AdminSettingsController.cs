using Attendance.Api.DTOs;
using Attendance.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Attendance.Api.Controllers;

[ApiController]
[Route("admin/settings")]
[Authorize(Roles = "Admin")]
public class AdminSettingsController : ControllerBase
{
    private readonly IAppSettingRepository _repository;

    public AdminSettingsController(IAppSettingRepository repository)
    {
        _repository = repository;
    }

    [HttpGet]
    public async Task<IActionResult> GetSettings()
    {
        var settings = await _repository.GetAllAsync();

        return Ok(settings);
    }

    [HttpPatch]
    public async Task<IActionResult> UpdateSetting(
        [FromBody] UpdateAppSettingRequest request)
    {
        var allowedKeys = new[]
        {
            "CompanyTimeZoneId",
            "UnpaidBreakThresholdHours",
            "UnpaidBreakMinutes",
            "HijriAdjustment"
        };

        if (!allowedKeys.Contains(request.Key))
            return BadRequest("Unknown setting key.");

        if (request.Key == "CompanyTimeZoneId")
        {
        if (string.IsNullOrWhiteSpace(request.Value))
        return BadRequest("Invalid time zone.");

        try
        {
        TimeZoneInfo.FindSystemTimeZoneById(request.Value);
            }
            catch (TimeZoneNotFoundException)
            {
                return BadRequest("Invalid time zone.");
            }
            catch (InvalidTimeZoneException)
            {
                return BadRequest("Invalid time zone.");
            }
        }
        else
        {
            if (!int.TryParse(request.Value, out var numericValue))
                return BadRequest("Value must be an integer.");

            if (request.Key == "HijriAdjustment" &&
                (numericValue < -2 || numericValue > 2))
            {
                return BadRequest("HijriAdjustment must be between -2 and 2.");
            }
        }

        var setting = await _repository.GetByKeyAsync(request.Key);

        if (setting == null)
            return NotFound("Setting not found.");

        setting.Value = request.Value;

        await _repository.UpdateAsync(setting);
        await _repository.SaveChangesAsync();

        return Ok(setting);
    }
}