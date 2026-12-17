using System.Text.Json;
using Attendance.Application.DTOs;
using Attendance.Application.Interfaces;
using Attendance.Domain.Entities;
using Attendance.Domain.Enums;

namespace Attendance.Application.Services;

public class AdminAttendanceService
{
    private readonly IAttendanceRecordRepository _attendanceRepository;
    private readonly TimeProvider _timeProvider;

    public AdminAttendanceService(
        IAttendanceRecordRepository attendanceRepository,
        TimeProvider timeProvider)
    {
        _attendanceRepository = attendanceRepository;
        _timeProvider = timeProvider;
    }

    public async Task<(string? ErrorCode, AttendanceRecord? Record)> CreateAsync(
        CreateAdminAttendanceRequest request,
        int changedByUserId)
    {
        if (request.CheckInAtUtc == default)
            return ("attendance.invalid-check-in", null);

        if (request.CheckOutAtUtc.HasValue &&
            request.CheckOutAtUtc.Value < request.CheckInAtUtc)
            return ("attendance.invalid-time-range", null);

        if (!await _attendanceRepository.EmployeeExistsAsync(request.EmployeeId))
            return ("attendance.employee-not-found", null);

        var existing = await _attendanceRepository
            .GetByEmployeeAndAttendanceDateAsync(
                request.EmployeeId,
                request.AttendanceDate);

        if (existing != null)
            return ("attendance.record-already-exists", null);

        var record = new AttendanceRecord
        {
            EmployeeId = request.EmployeeId,
            AttendanceDate = request.AttendanceDate,
            CheckInAtUtc = DateTime.SpecifyKind(request.CheckInAtUtc, DateTimeKind.Utc),
            CheckOutAtUtc = request.CheckOutAtUtc.HasValue
                ? DateTime.SpecifyKind(request.CheckOutAtUtc.Value, DateTimeKind.Utc)
                : null,
            Source = AttendanceSource.AdminCorrection,
            Notes = request.Notes
        };

        var audit = new AttendanceRecordAudit
        {
            Record = record,
            ChangedByUserId = changedByUserId,
            ChangedAtUtc = _timeProvider.GetUtcNow().UtcDateTime,
            OldJson = null,
            NewJson = SerializeRecord(record)
        };

        await _attendanceRepository.AddAsync(record);
        await _attendanceRepository.AddAuditAsync(audit);
        await _attendanceRepository.SaveChangesAsync();

        return (null, record);
    }

    public async Task<(string? ErrorCode, AttendanceRecord? Record)> CorrectAsync(
        int recordId,
        CorrectAttendanceRequest request,
        int changedByUserId)
    {
        if (request.CheckInAtUtc == default)
            return ("attendance.invalid-check-in", null);

        if (request.CheckOutAtUtc.HasValue &&
            request.CheckOutAtUtc.Value < request.CheckInAtUtc)
            return ("attendance.invalid-time-range", null);

        var record = await _attendanceRepository.GetByIdForUpdateAsync(recordId);
        if (record == null)
            return ("attendance.record-not-found", null);

        var oldJson = SerializeRecord(record);

        record.CheckInAtUtc =
            DateTime.SpecifyKind(request.CheckInAtUtc, DateTimeKind.Utc);
        record.CheckOutAtUtc = request.CheckOutAtUtc.HasValue
            ? DateTime.SpecifyKind(request.CheckOutAtUtc.Value, DateTimeKind.Utc)
            : null;
        record.Notes = request.Notes;
        record.Source = AttendanceSource.AdminCorrection;

        var audit = new AttendanceRecordAudit
        {
            Record = record,
            ChangedByUserId = changedByUserId,
            ChangedAtUtc = _timeProvider.GetUtcNow().UtcDateTime,
            OldJson = oldJson,
            NewJson = SerializeRecord(record)
        };

        await _attendanceRepository.AddAuditAsync(audit);
        await _attendanceRepository.SaveChangesAsync();

        return (null, record);
    }

    public Task<(List<AttendanceRecord> Items, int TotalCount)> GetPagedAsync(
    int? employeeId,
    DateOnly? from,
    DateOnly? to,
    int page,
    int pageSize)
{
    return _attendanceRepository.GetAdminRecordsPagedAsync(
        employeeId,
        from,
        to,
        page,
        pageSize);
}

    private static string SerializeRecord(AttendanceRecord record)
    {
        return JsonSerializer.Serialize(new
        {
            record.EmployeeId,
            record.AttendanceDate,
            record.CheckInAtUtc,
            record.CheckOutAtUtc,
            Source = record.Source.ToString(),
            record.Notes
        });
    }
}
