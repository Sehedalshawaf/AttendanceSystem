
namespace Attendance.Application.Reports;

public sealed record OvertimeReportRow(
    DateOnly Date,
    string Code,
    string Name,
    string DayType,
    decimal WorkedHours,
    decimal OvertimeHours);
