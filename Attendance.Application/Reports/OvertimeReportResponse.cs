
namespace Attendance.Application.Reports;

public sealed record OvertimeReportResponse(
    List<OvertimeReportRow> Rows,
    List<OvertimeReportSummary> Summaries);