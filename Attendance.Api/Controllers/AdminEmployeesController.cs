using Attendance.Application.DTOs;
using Attendance.Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Attendance.Api.Controllers;

[ApiController]
[Route("admin/employees")]
[Authorize(Roles = "Admin")]
public class AdminEmployeesController : ControllerBase
{
    private readonly EmployeeService _employeeService;

    public AdminEmployeesController(EmployeeService employeeService)
    {
        _employeeService = employeeService;
    }

    [HttpPost]
    public async Task<IActionResult> Create(
        [FromBody] CreateEmployeeRequest request)
    {
        var employee = await _employeeService.CreateEmployeeAsync(request);

        return Ok(new
        {
            employee.Id,
            employee.Code,
            employee.FirstName,
            employee.LastName,
            employee.UserId
        });
    }

[HttpGet]
public async Task<IActionResult> GetAll(
    [FromQuery] string? search,
    [FromQuery] bool? active,
    [FromQuery] int page = 1,
    [FromQuery] int pageSize = 10)
{
    if (page < 1)
{
    ModelState.AddModelError(
        "page",
        "Page must be greater than zero.");

    return ValidationProblem(ModelState);
}

if (pageSize < 1)
{
    ModelState.AddModelError(
        "pageSize",
        "PageSize must be greater than zero.");

    return ValidationProblem(ModelState);
}

    pageSize = Math.Min(pageSize, 100);

    var result = await _employeeService.GetEmployeesAsync(
        search, active, page, pageSize);

    return Ok(new
    {
        items = result.Items.Select(e => new
        {
            e.Id,
            e.Code,
            e.FirstName,
            e.LastName,
            e.IsActive,
            e.RequiredHoursPerDay,
            e.AnnualVacationDays,
            e.HireDate
        }),
        total = result.TotalCount,
        page,
        pageSize
    });
}

[HttpGet("{id:int}")]
public async Task<IActionResult> GetById(int id)
{
    var employee = await _employeeService.GetEmployeeByIdAsync(id);

    if (employee == null)
{
    return Problem(
        statusCode: StatusCodes.Status404NotFound,
        title: "Employee not found",
        detail: "The requested employee was not found.");
}
var remainingVacationDays =
    await _employeeService.GetEmployeeVacationBalanceAsync(id);

    return Ok(new
    {
        employee.Id,
        employee.Code,
        employee.FirstName,
        employee.LastName,
        employee.UserId,
        employee.RequiredHoursPerDay,
        employee.AnnualVacationDays,
        RemainingVacationDays = remainingVacationDays,
        employee.HireDate,
        employee.IsActive,
        employee.DeactivatedAtUtc
    });
}
[HttpPatch("{id:int}")]
public async Task<IActionResult> Update(
    int id,
    [FromBody] UpdateEmployeeRequest request)
{
    var employee = await _employeeService.UpdateEmployeeAsync(id, request);

    if (employee == null)
{
    return Problem(
        statusCode: StatusCodes.Status404NotFound,
        title: "Employee not found",
        detail: "The requested employee was not found.");
}

    return Ok(new
    {
        employee.Id,
        employee.Code,
        employee.FirstName,
        employee.LastName,
        employee.RequiredHoursPerDay,
        employee.AnnualVacationDays,
        employee.HireDate
    });
}
[HttpPost("{id:int}/reset-password")]
public async Task<IActionResult> ResetPassword(
    int id,
    [FromBody] ResetEmployeePasswordRequest request)
{

    var success = await _employeeService.ResetEmployeePasswordAsync(
        id,
        request.NewPassword);

    if (!success)
{
    return Problem(
        statusCode: StatusCodes.Status404NotFound,
        title: "Employee not found",
        detail: "The requested employee was not found.");
}

    return NoContent();
}
[HttpPost("{id:int}/deactivate")]
public async Task<IActionResult> Deactivate(int id)
{
    var success = await _employeeService.DeactivateEmployeeAsync(id);

    if (!success)
{
    return Problem(
        statusCode: StatusCodes.Status404NotFound,
        title: "Employee not found",
        detail: "The requested employee was not found.");
}

    return NoContent();
}
[HttpPost("{id:int}/reactivate")]
public async Task<IActionResult> Reactivate(int id)
{
    var success = await _employeeService.ReactivateEmployeeAsync(id);

    if (!success)
{
    return Problem(
        statusCode: StatusCodes.Status404NotFound,
        title: "Employee not found",
        detail: "The requested employee was not found.");
}

    return NoContent();
}
}