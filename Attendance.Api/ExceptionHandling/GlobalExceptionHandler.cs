
using System.Text.Json;
using Attendance.Application.Exceptions;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;

namespace Attendance.Api.ExceptionHandling;

public class GlobalExceptionHandler : IExceptionHandler
{
    private readonly ILogger<GlobalExceptionHandler> _logger;

    public GlobalExceptionHandler(
        ILogger<GlobalExceptionHandler> logger)
    {
        _logger = logger;
    }

    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken)
    {

var businessException = exception as BusinessException;

var businessCode = businessException?.Code;

var statusCode = businessCode switch
{
    "check-in.duplicate" =>
        StatusCodes.Status409Conflict,

    "check-in.outside-window" =>
        StatusCodes.Status422UnprocessableEntity,

    "check-out.no-check-in" =>
        StatusCodes.Status409Conflict,

    "attendance.invalid-date-range" =>
        StatusCodes.Status400BadRequest,

    "leave.overlap" =>
        StatusCodes.Status409Conflict,

    "leave.exceeds-balance" =>
        StatusCodes.Status409Conflict,

    "leave.invalid-range" =>
        StatusCodes.Status400BadRequest,

    "leave.invalid-state" =>
        StatusCodes.Status409Conflict,

    "holiday.generated-exists" =>
        StatusCodes.Status409Conflict,

    "holiday.date-conflict" =>
        StatusCodes.Status409Conflict,

    "attendance-window.invalid" =>
        StatusCodes.Status400BadRequest,

    "attendance-window.duplicate" =>
        StatusCodes.Status409Conflict,

    "work-schedule.invalid-date" =>
        StatusCodes.Status400BadRequest,

    "work-schedule.invalid-days" =>
        StatusCodes.Status400BadRequest,

    "work-schedule.duplicate" =>
        StatusCodes.Status409Conflict,

    _ => StatusCodes.Status500InternalServerError
};

var code = statusCode == StatusCodes.Status500InternalServerError
    ? "system.internal-error"
    : businessCode!;


        _logger.LogError(
            exception,
            "Request failed with error code {ErrorCode}",
            code);

        var problemDetails = new ProblemDetails
        {
            Status = statusCode,
            Title = statusCode == StatusCodes.Status500InternalServerError
                ? "An unexpected error occurred."
                : "Request failed",
            Type = $"urn:attendance:error:{code}",
            Detail = statusCode == StatusCodes.Status500InternalServerError
                ? "An unexpected server error occurred."
                : exception.Message
        };

        problemDetails.Extensions["code"] = code;

        httpContext.Response.StatusCode = statusCode;
        httpContext.Response.ContentType = "application/problem+json";

        await JsonSerializer.SerializeAsync(
            httpContext.Response.Body,
            problemDetails,
            cancellationToken: cancellationToken);

        return true;
    }
}
