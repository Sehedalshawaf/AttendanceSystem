namespace Attendance.Application.Reports;

public sealed record AttendanceReportRow(
    DateOnly Date,
    string EmployeeCode,
    string EmployeeName,
    DayType DayType,
    TimeOnly? CheckIn,
    TimeOnly? CheckOut,
    decimal WorkedHours,
    decimal RequiredHours,
    int LateMinutes,
    int EarlyLeaveMinutes,
    decimal Overtime,
    DayStatus DayStatus);