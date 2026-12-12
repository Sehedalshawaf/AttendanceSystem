
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Attendance.Application.DTOs;
using Attendance.Application.Interfaces;
using Attendance.Domain.Entities;
using Attendance.Domain.Enums;
using Attendance.Infrastructure.Persistence;
using Attendance.Tests.Integration.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Attendance.Tests.Integration;

public class AttendanceReportTests : IClassFixture<AttendanceApiFactory>
{
    private readonly AttendanceApiFactory _factory;

    public AttendanceReportTests(AttendanceApiFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task GetAttendanceReport_AsAdmin_ReturnsRowsAndSummariesForTwoEmployees()
    {
        const string password = "TestPassword123!";
        var suffix = Guid.NewGuid().ToString("N");
        var now = DateTime.UtcNow;

        var from = new DateOnly(2026, 6, 1);
        var to = new DateOnly(2026, 6, 10);

        int employee1Id;
        int employee2Id;
        string adminEmail = $"admin-report-{suffix}@example.com";

        using (var scope = _factory.CreateDbContextScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AttendanceDbContext>();
            var hasher = scope.ServiceProvider.GetRequiredService<IPasswordHasher>();

            var admin = new User
            {
                Email = adminEmail,
                PasswordHash = hasher.Hash(password),
                Role = UserRole.Admin,
                IsActive = true,
                CreatedAtUtc = now,
                UpdatedAtUtc = now
            };

            var employeeUser1 = new User
            {
                Email = $"employee1-report-{suffix}@example.com",
                PasswordHash = hasher.Hash(password),
                Role = UserRole.Employee,
                IsActive = true,
                CreatedAtUtc = now,
                UpdatedAtUtc = now
            };

            var employeeUser2 = new User
            {
                Email = $"employee2-report-{suffix}@example.com",
                PasswordHash = hasher.Hash(password),
                Role = UserRole.Employee,
                IsActive = true,
                CreatedAtUtc = now,
                UpdatedAtUtc = now
            };

            var employeeUser3 = new User
{
    Email = $"employee3-report-{suffix}@example.com",
    PasswordHash = hasher.Hash(password),
    Role = UserRole.Employee,
    IsActive = true,
    CreatedAtUtc = now,
    UpdatedAtUtc = now
};

            var employee1 = new Employee
            {
                User = employeeUser1,
                FirstName = "Report",
                LastName = "EmployeeOne",
                Code = $"EMP-R1{suffix}",
                RequiredHoursPerDay = 8m,
                AnnualVacationDays = 20,
                HireDate = now,
                IsActive = true
            };

            var employee2 = new Employee
            {
                User = employeeUser2,
                FirstName = "Report",
                LastName = "EmployeeTwo",
                Code = $"EMP-R2{suffix}",
                RequiredHoursPerDay = 8m,
                AnnualVacationDays = 20,
                HireDate = now,
                IsActive = true
            };

            var employee3 = new Employee
{
    User = employeeUser3,
    FirstName = "Report",
    LastName = "InactiveEmployee",
    Code = $"EMP-R3{suffix}",
    RequiredHoursPerDay = 8m,
    AnnualVacationDays = 20,
    HireDate = now,
    IsActive = false
};

            db.Users.Add(admin);
            db.Employees.AddRange(employee1, employee2, employee3);
            await db.SaveChangesAsync();

            employee1Id = employee1.Id;
            employee2Id = employee2.Id;

            db.WorkDayScheduleVersions.Add(new WorkDayScheduleVersion
            {
                EffectiveFrom = new DateOnly(2026, 1, 1),
                CreatedByUserId = admin.Id,
                CreatedAtUtc = now,
                Days = Enumerable.Range(0, 7)
                    .Select(day => new WorkDayScheduleDay
                    {
                        DayOfWeek = (byte)day,
                        IsWorkDay = day >= 1 && day <= 5
                    })
                    .ToList()
            });

            db.AttendanceWindowVersions.Add(new AttendanceWindowVersion
            {
                EffectiveFrom = new DateOnly(2026, 1, 1),
                DayAnchorLocalTime = new TimeOnly(4, 0),
                CheckInOpensLocalTime = new TimeOnly(8, 0),
                CheckInClosesLocalTime = new TimeOnly(9, 0),
                StartLocalTime = new TimeOnly(9, 30),
                EndLocalTime = new TimeOnly(17, 30),
                GraceMinutes = 10
            });

           db.Holidays.AddRange(
    new Holiday
    {
        Date = new DateTime(2026, 6, 3),
        Name = "Report Full Holiday",
        IsHalfDay = false,
        CreatedByUserId = admin.Id
    },
    new Holiday
    {
        Date = new DateTime(2026, 6, 4),
        Name = "Report Half Day Holiday",
        IsHalfDay = true,
        CreatedByUserId = admin.Id
    });

            db.AttendanceRecords.AddRange(
                new AttendanceRecord
                {
                    EmployeeId = employee1Id,
                    AttendanceDate = new DateOnly(2026, 6, 1),
                    CheckInAtUtc = new DateTime(2026, 6, 1, 6, 30, 0, DateTimeKind.Utc),
                    CheckOutAtUtc = new DateTime(2026, 6, 1, 14, 30, 0, DateTimeKind.Utc),
                    Source = AttendanceSource.Employee
                },
                new AttendanceRecord
                {
                    EmployeeId = employee2Id,
                    AttendanceDate = new DateOnly(2026, 6, 1),
                    CheckInAtUtc = new DateTime(2026, 6, 1, 6, 30, 0, DateTimeKind.Utc),
                    CheckOutAtUtc = new DateTime(2026, 6, 1, 14, 30, 0, DateTimeKind.Utc),
                    Source = AttendanceSource.Employee
                },
                new AttendanceRecord
                {
                    EmployeeId = employee2Id,
                    AttendanceDate = new DateOnly(2026, 6, 2),
                    CheckInAtUtc = new DateTime(2026, 6, 2, 6, 30, 0, DateTimeKind.Utc),
                    CheckOutAtUtc = null,
                    Source = AttendanceSource.Employee
                });

            db.LeaveRequests.Add(new LeaveRequest
            {
                EmployeeId = employee1Id,
                StartDate = new DateOnly(2026, 6, 5),
                EndDate = new DateOnly(2026, 6, 5),
                Type = LeaveType.Vacation,
                Status = LeaveStatus.Approved,
                Reason = "Attendance report test",
                DecidedByUserId = admin.Id,
                DecidedAtUtc = now
            });

            await db.SaveChangesAsync();
        }

        using var client = _factory.CreateTestClient();

        var loginResponse = await client.PostAsJsonAsync(
            "/auth/login",
            new LoginRequest
            {
                Email = adminEmail,
                Password = password
            });

        Assert.Equal(HttpStatusCode.OK, loginResponse.StatusCode);

        var login = await loginResponse.Content.ReadFromJsonAsync<LoginResponse>();
        Assert.NotNull(login);

        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", login.AccessToken);

        // Task 18 - Missing Attendance Report
var missingResponse = await client.GetAsync(
    $"/admin/reports/missing?employeeIds={employee1Id},{employee2Id}&from={from:yyyy-MM-dd}&to={to:yyyy-MM-dd}");

Assert.Equal(HttpStatusCode.OK, missingResponse.StatusCode);

using var missingDocument = JsonDocument.Parse(
    await missingResponse.Content.ReadAsStringAsync());

var missingRows = missingDocument.RootElement
    .GetProperty("rows");

// Employee 1 - Kayıt olmayan gün: NoCheckIn
var noCheckIn = missingRows.EnumerateArray().Single(row =>
    row.GetProperty("date").GetString() == "2026-06-02" &&
    row.GetProperty("employeeCode").GetString()!.StartsWith("EMP-R1"));

Assert.Equal(
    "NoCheckIn",
    noCheckIn.GetProperty("reason").GetString());

// Employee 2 - Çıkış kaydı olmayan gün: MissingCheckOut
var missingCheckoutRow = missingRows.EnumerateArray().Single(row =>
    row.GetProperty("date").GetString() == "2026-06-02" &&
    row.GetProperty("employeeCode").GetString()!.StartsWith("EMP-R2"));

    Assert.Equal(
    "MissingCheckOut",
    missingCheckoutRow.GetProperty("reason").GetString());

// Tam gün tatil rapora dahil edilmemeli
Assert.DoesNotContain(
    missingRows.EnumerateArray(),
    row => row.GetProperty("date").GetString() == "2026-06-03");

// Yarım gün tatil, IsHolidayFull olmadığı için dahil edilmeli
Assert.Contains(
    missingRows.EnumerateArray(),
    row => row.GetProperty("date").GetString() == "2026-06-04");

// Onaylanmış izin rapora dahil edilmemeli
Assert.DoesNotContain(
    missingRows.EnumerateArray(),
    row => row.GetProperty("date").GetString() == "2026-06-05" &&
           row.GetProperty("employeeCode").GetString()!.StartsWith("EMP-R1"));

// Çalışma günü olmayan Cumartesi rapora dahil edilmemeli
Assert.DoesNotContain(
    missingRows.EnumerateArray(),
    row => row.GetProperty("date").GetString() == "2026-06-06");

    // employeeIds boş gönderildiğinde tüm aktif çalışanlar gelmeli
var missingAllActiveResponse = await client.GetAsync(
    $"/admin/reports/missing?employeeIds=&from={from:yyyy-MM-dd}&to={to:yyyy-MM-dd}");

Assert.Equal(
    HttpStatusCode.OK,
    missingAllActiveResponse.StatusCode);

using var missingAllActiveDocument = JsonDocument.Parse(
    await missingAllActiveResponse.Content.ReadAsStringAsync());

var missingAllActiveRows = missingAllActiveDocument.RootElement
    .GetProperty("rows");

Assert.Contains(
    missingAllActiveRows.EnumerateArray(),
    row => row.GetProperty("employeeCode").GetString()!
        .StartsWith($"EMP-R1{suffix}"));

Assert.Contains(
    missingAllActiveRows.EnumerateArray(),
    row => row.GetProperty("employeeCode").GetString()!
        .StartsWith($"EMP-R2{suffix}"));

Assert.DoesNotContain(
    missingAllActiveRows.EnumerateArray(),
    row => row.GetProperty("employeeCode").GetString()!
        .StartsWith($"EMP-R3{suffix}"));

// Başlangıç tarihi bitiş tarihinden sonra
var missingReversedDateResponse = await client.GetAsync(
    "/admin/reports/missing?from=2026-06-10&to=2026-06-01");

Assert.Equal(
    HttpStatusCode.BadRequest,
    missingReversedDateResponse.StatusCode);

// 366 günü aşan tarih aralığı
var missingOverLimitResponse = await client.GetAsync(
    "/admin/reports/missing?from=2025-01-01&to=2026-01-02");

Assert.Equal(
    HttpStatusCode.BadRequest,
    missingOverLimitResponse.StatusCode);

// Geçersiz çalışan ID
var missingInvalidEmployeeResponse = await client.GetAsync(
    "/admin/reports/missing?employeeIds=0&from=2026-06-01&to=2026-06-10");

Assert.Equal(
    HttpStatusCode.BadRequest,
    missingInvalidEmployeeResponse.StatusCode);

        var response = await client.GetAsync(
            $"/admin/reports/attendance?employeeIds={employee1Id},{employee2Id}&from={from:yyyy-MM-dd}&to={to:yyyy-MM-dd}");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var responseJson = await response.Content.ReadAsStringAsync();

        

        using var document = JsonDocument.Parse(responseJson);

        var root = document.RootElement;
        var rows = root.GetProperty("rows");
        var summaries = root.GetProperty("summaries");

        Assert.Equal(20, rows.GetArrayLength());
        Assert.Equal(2, summaries.GetArrayLength());


// Normal çalışma günü
var normalDay = rows.EnumerateArray().Single(row =>
    row.GetProperty("date").GetString() == "2026-06-01" &&
    row.GetProperty("employeeCode").GetString()!.StartsWith("EMP-R1"));

Assert.Equal(0, normalDay.GetProperty("dayType").GetInt32());
Assert.Equal(0, normalDay.GetProperty("dayStatus").GetInt32());
Assert.Equal(7m, normalDay.GetProperty("workedHours").GetDecimal());
Assert.Equal(8m, normalDay.GetProperty("requiredHours").GetDecimal());
Assert.Equal(0, normalDay.GetProperty("earlyLeaveMinutes").GetInt32());

// Tam gün tatil
var fullHoliday = rows.EnumerateArray().Single(row =>
    row.GetProperty("date").GetString() == "2026-06-03" &&
    row.GetProperty("employeeCode").GetString()!.StartsWith("EMP-R1"));

Assert.Equal(2, fullHoliday.GetProperty("dayType").GetInt32());
Assert.Equal(4, fullHoliday.GetProperty("dayStatus").GetInt32());
Assert.Equal(0m, fullHoliday.GetProperty("requiredHours").GetDecimal());

// Yarım gün tatil
var halfDayHoliday = rows.EnumerateArray().Single(row =>
    row.GetProperty("date").GetString() == "2026-06-04" &&
    row.GetProperty("employeeCode").GetString()!.StartsWith("EMP-R1"));

Assert.Equal(3, halfDayHoliday.GetProperty("dayType").GetInt32());
Assert.Equal(4, halfDayHoliday.GetProperty("dayStatus").GetInt32());
Assert.Equal(4m, halfDayHoliday.GetProperty("requiredHours").GetDecimal());

// Onaylı izin
var approvedLeave = rows.EnumerateArray().Single(row =>
    row.GetProperty("date").GetString() == "2026-06-05" &&
    row.GetProperty("employeeCode").GetString()!.StartsWith("EMP-R1"));

Assert.Equal(3, approvedLeave.GetProperty("dayStatus").GetInt32());

// Çalışma günü olmayan Cumartesi
var nonWorkDay = rows.EnumerateArray().Single(row =>
    row.GetProperty("date").GetString() == "2026-06-06" &&
    row.GetProperty("employeeCode").GetString()!.StartsWith("EMP-R1"));

Assert.Equal(1, nonWorkDay.GetProperty("dayType").GetInt32());
Assert.Equal(5, nonWorkDay.GetProperty("dayStatus").GetInt32());
Assert.Equal(0m, nonWorkDay.GetProperty("requiredHours").GetDecimal());

// Eksik çıkış
var missingCheckOut = rows.EnumerateArray().Single(row =>
    row.GetProperty("date").GetString() == "2026-06-02" &&
    row.GetProperty("employeeCode").GetString()!.StartsWith("EMP-R2"));

Assert.Equal(6, missingCheckOut.GetProperty("dayStatus").GetInt32());
Assert.Equal(JsonValueKind.Null,
    missingCheckOut.GetProperty("checkOut").ValueKind);

// Çalışan özetleri
var summary1 = summaries.EnumerateArray().Single(summary =>
    summary.GetProperty("employeeCode").GetString()!.StartsWith("EMP-R1"));

var summary2 = summaries.EnumerateArray().Single(summary =>
    summary.GetProperty("employeeCode").GetString()!.StartsWith("EMP-R2"));

Assert.Equal(7m, summary1.GetProperty("totalWorkedHours").GetDecimal());
Assert.Equal(52m, summary1.GetProperty("totalRequiredHours").GetDecimal());
Assert.Equal(4, summary1.GetProperty("absentDays").GetInt32());
Assert.Equal(1, summary1.GetProperty("onLeaveDays").GetInt32());
Assert.Equal(0, summary1.GetProperty("totalLateMinutes").GetInt32());
Assert.Equal(0, summary1.GetProperty("totalEarlyLeaveMinutes").GetInt32());
Assert.Equal(0m, summary1.GetProperty("totalOvertime").GetDecimal());
Assert.Equal(0, summary1.GetProperty("lateDays").GetInt32());

Assert.Equal(0, summary2.GetProperty("totalLateMinutes").GetInt32());
Assert.Equal(0, summary2.GetProperty("totalEarlyLeaveMinutes").GetInt32());
Assert.Equal(0m, summary2.GetProperty("totalOvertime").GetDecimal());
Assert.Equal(0, summary2.GetProperty("lateDays").GetInt32());

Assert.Equal(7m, summary2.GetProperty("totalWorkedHours").GetDecimal());
Assert.Equal(52m, summary2.GetProperty("totalRequiredHours").GetDecimal());
Assert.Equal(4, summary2.GetProperty("absentDays").GetInt32());
Assert.Equal(0, summary2.GetProperty("onLeaveDays").GetInt32());


        Assert.Contains(
            rows.EnumerateArray(),
            row => row.GetProperty("date").GetString() == "2026-06-03");

        Assert.Contains(
            rows.EnumerateArray(),
            row => row.GetProperty("date").GetString() == "2026-06-04");

        Assert.Contains(
            rows.EnumerateArray(),
            row => row.GetProperty("date").GetString() == "2026-06-05");

        Assert.Contains(
            rows.EnumerateArray(),
            row => row.GetProperty("date").GetString() == "2026-06-06");

    
    // Başlangıç tarihi bitiş tarihinden sonra
var reversedDateResponse = await client.GetAsync(
    "/admin/reports/attendance?from=2026-06-10&to=2026-06-01");

Assert.Equal(
    HttpStatusCode.BadRequest,
    reversedDateResponse.StatusCode);

// 366 günü aşan tarih aralığı
var overLimitResponse = await client.GetAsync(
    "/admin/reports/attendance?from=2025-01-01&to=2026-01-02");

Assert.Equal(
    HttpStatusCode.BadRequest,
    overLimitResponse.StatusCode);

// Geçersiz çalışan ID
var invalidEmployeeResponse = await client.GetAsync(
    "/admin/reports/attendance?employeeIds=0&from=2026-06-01&to=2026-06-10");

Assert.Equal(
    HttpStatusCode.BadRequest,
    invalidEmployeeResponse.StatusCode);

    // employeeIds gönderilmediğinde tüm aktif çalışanlar gelmeli
var allActiveResponse = await client.GetAsync(
    $"/admin/reports/attendance?from={from:yyyy-MM-dd}&to={to:yyyy-MM-dd}");

Assert.Equal(HttpStatusCode.OK, allActiveResponse.StatusCode);

using var allActiveDocument = JsonDocument.Parse(
    await allActiveResponse.Content.ReadAsStringAsync());

Assert.Equal(
    20,
    allActiveDocument.RootElement
        .GetProperty("rows")
        .GetArrayLength());

Assert.Equal(
    2,
    allActiveDocument.RootElement
        .GetProperty("summaries")
        .GetArrayLength());

    Assert.DoesNotContain(
    allActiveDocument.RootElement
        .GetProperty("rows")
        .EnumerateArray(),
    row => row.GetProperty("employeeCode")
        .GetString() == $"EMP-R3{suffix}");
    }

    [Fact]
public async Task GetAttendanceReport_WithoutAuthentication_ReturnsUnauthorized()
{
    using var client = _factory.CreateTestClient();

    var response = await client.GetAsync(
        "/admin/reports/attendance?from=2026-06-01&to=2026-06-10");

    Assert.Equal(
        HttpStatusCode.Unauthorized,
        response.StatusCode);
}

    
}
