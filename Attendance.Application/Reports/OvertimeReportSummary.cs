
namespace Attendance.Application.Reports;

public sealed record OvertimeReportSummary(
    int EmployeeId,
    string EmployeeCode,
    string EmployeeName,
    decimal RegularOvertimeHours,
    decimal WeekendOvertimeHours,
    decimal HolidayOvertimeHours,
    decimal TotalOvertimeHours);
