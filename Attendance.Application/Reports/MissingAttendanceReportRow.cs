namespace Attendance.Application.Reports;

public sealed record MissingAttendanceReportRow(
    DateOnly Date,
    string EmployeeCode,
    string EmployeeName,
    string Reason);