using System.ComponentModel.DataAnnotations;
using Attendance.Domain.Enums;

namespace Attendance.Application.Leaves;

public sealed class CreateLeaveRequest
{
    [Required]
    public DateOnly? StartDate { get; set; }

    [Required]
    public DateOnly? EndDate { get; set; }

    public LeaveType Type { get; set; }

    [StringLength(500)]
    public string? Reason { get; set; }
}

public sealed class AdjustLeaveBalanceRequest
{
    [Range(1, 9999)]
    public int Year { get; set; }

    public int Delta { get; set; }

    [Required]
    [StringLength(500, MinimumLength = 1)]
    public string Reason { get; set; } = string.Empty;
}

public sealed record LeaveResponse(
    int Id,
    int EmployeeId,
    DateOnly StartDate,
    DateOnly EndDate,
    LeaveType Type,
    LeaveStatus Status,
    string? Reason,
    int? DecidedByUserId,
    DateTime? DecidedAtUtc,
    DateTime CreatedAtUtc
);

public sealed record LeaveOperationResult(
    LeaveResponse? Value,
    int StatusCode,
    string? ErrorCode = null
)
{
    public bool IsSuccess => ErrorCode is null;
}

public sealed record LeaveBalanceResponse(
    int EmployeeId,
    int Year,
    int Balance
);