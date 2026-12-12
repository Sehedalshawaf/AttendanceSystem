namespace Attendance.Application.Reports;

public sealed record MissingAttendanceReportResponse(
    List<MissingAttendanceReportRow> Rows);