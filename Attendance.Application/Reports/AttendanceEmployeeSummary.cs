namespace Attendance.Application.Reports;

public sealed record AttendanceEmployeeSummary(
    int EmployeeId,
    string EmployeeCode,
    string EmployeeName,
    decimal TotalWorkedHours,
    decimal TotalRequiredHours,
    int TotalLateMinutes,
    int TotalEarlyLeaveMinutes,
    decimal TotalOvertime,
    int AbsentDays,
    int OnLeaveDays,
    int LateDays);