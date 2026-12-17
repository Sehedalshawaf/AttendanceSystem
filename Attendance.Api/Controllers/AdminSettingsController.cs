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
public async Task<IActionResult> GetSettings(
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

    var (items, totalCount) = await _repository.GetPagedAsync(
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
    {
        return Problem(
            statusCode: StatusCodes.Status400BadRequest,
            title: "Unknown setting key",
            detail: "Unknown setting key.");
    }

    if (request.Key == "CompanyTimeZoneId")
    {
        if (string.IsNullOrWhiteSpace(request.Value))
        {
            return Problem(
                statusCode: StatusCodes.Status400BadRequest,
                title: "Invalid time zone",
                detail: "Invalid time zone.");
        }

        try
        {
            TimeZoneInfo.FindSystemTimeZoneById(request.Value);
        }
        catch (TimeZoneNotFoundException)
        {
            return Problem(
                statusCode: StatusCodes.Status400BadRequest,
                title: "Invalid time zone",
                detail: "Invalid time zone.");
        }
        catch (InvalidTimeZoneException)
        {
            return Problem(
                statusCode: StatusCodes.Status400BadRequest,
                title: "Invalid time zone",
                detail: "Invalid time zone.");
        }
    }
    else
    {
        if (!int.TryParse(request.Value, out var numericValue))
        {
            return Problem(
                statusCode: StatusCodes.Status400BadRequest,
                title: "Invalid setting value",
                detail: "Value must be an integer.");
        }

        if (request.Key == "HijriAdjustment" &&
            (numericValue < -2 || numericValue > 2))
        {
            return Problem(
                statusCode: StatusCodes.Status400BadRequest,
                title: "Invalid Hijri adjustment",
                detail: "HijriAdjustment must be between -2 and 2.");
        }
    }

    var setting = await _repository.GetByKeyAsync(request.Key);

    if (setting == null)
    {
        return Problem(
            statusCode: StatusCodes.Status404NotFound,
            title: "Setting not found",
            detail: "Setting not found.");
    }

    setting.Value = request.Value;

    await _repository.UpdateAsync(setting);
    await _repository.SaveChangesAsync();

    return Ok(setting);
}
}