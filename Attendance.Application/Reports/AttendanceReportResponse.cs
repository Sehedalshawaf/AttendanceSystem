namespace Attendance.Application.Reports;

public sealed record AttendanceReportResponse(
    List<AttendanceReportRow> Rows,
    List<AttendanceEmployeeSummary> Summaries);