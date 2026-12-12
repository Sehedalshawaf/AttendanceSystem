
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
using Microsoft.Extensions.DependencyInjection;

namespace Attendance.Tests.Integration;

public class OvertimeReportTests : IClassFixture<AttendanceApiFactory>
{
    private readonly AttendanceApiFactory _factory;

    public OvertimeReportTests(AttendanceApiFactory factory)
    {
        _factory = factory;
    }


[Fact]
public async Task GetOvertimeReport_AsAdmin_ReturnsRowsAndEmployeeSummary()
{
    const string password = "TestPassword123!";
    var suffix = Guid.NewGuid().ToString("N");
    var now = DateTime.UtcNow;

    var from = new DateOnly(2026, 6, 1);
    var to = new DateOnly(2026, 6, 6);

    var adminEmail = $"admin-overtime-{suffix}@example.com";
    int employeeId;
    string employeeCode = $"EMP-OT{suffix}";

    using (var scope = _factory.CreateDbContextScope())
    {
        var db = scope.ServiceProvider
            .GetRequiredService<AttendanceDbContext>();

        var hasher = scope.ServiceProvider
            .GetRequiredService<IPasswordHasher>();

        var admin = new User
        {
            Email = adminEmail,
            PasswordHash = hasher.Hash(password),
            Role = UserRole.Admin,
            IsActive = true,
            CreatedAtUtc = now,
            UpdatedAtUtc = now
        };

        var employeeUser = new User
        {
            Email = $"employee-overtime-{suffix}@example.com",
            PasswordHash = hasher.Hash(password),
            Role = UserRole.Employee,
            IsActive = true,
            CreatedAtUtc = now,
            UpdatedAtUtc = now
        };

        var employee = new Employee
        {
            User = employeeUser,
            FirstName = "Overtime",
            LastName = "Employee",
            Code = employeeCode,
            RequiredHoursPerDay = 8m,
            AnnualVacationDays = 20,
            HireDate = now,
            IsActive = true
        };

        db.Users.Add(admin);
        db.Employees.Add(employee);

        await db.SaveChangesAsync();

        employeeId = employee.Id;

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
                Name = "Overtime Full Holiday",
                IsHalfDay = false,
                CreatedByUserId = admin.Id
            },
            new Holiday
            {
                Date = new DateTime(2026, 6, 4),
                Name = "Overtime Half Day Holiday",
                IsHalfDay = true,
                CreatedByUserId = admin.Id
            });

        db.AttendanceRecords.AddRange(
            // Normal çalışma günü: 10 saat - 1 saat mola = 9 saat.
            new AttendanceRecord
            {
                EmployeeId = employeeId,
                AttendanceDate = new DateOnly(2026, 6, 1),
                CheckInAtUtc = new DateTime(2026, 6, 1, 6, 30, 0, DateTimeKind.Utc),
                CheckOutAtUtc = new DateTime(2026, 6, 1, 16, 30, 0, DateTimeKind.Utc),
                Source = AttendanceSource.Employee
            },

            // Normal çalışma günü: 8 saat - 1 saat mola = 7 saat.
// Fazla mesai oluşmamalı.
new AttendanceRecord
{
    EmployeeId = employeeId,
    AttendanceDate = new DateOnly(2026, 6, 2),
    CheckInAtUtc = new DateTime(2026, 6, 2, 6, 30, 0, DateTimeKind.Utc),
    CheckOutAtUtc = new DateTime(2026, 6, 2, 14, 30, 0, DateTimeKind.Utc),
    Source = AttendanceSource.Employee
},

            // Tam gün tatil: 8 saat - 1 saat mola = 7 saat.
            new AttendanceRecord
            {
                EmployeeId = employeeId,
                AttendanceDate = new DateOnly(2026, 6, 3),
                CheckInAtUtc = new DateTime(2026, 6, 3, 6, 30, 0, DateTimeKind.Utc),
                CheckOutAtUtc = new DateTime(2026, 6, 3, 14, 30, 0, DateTimeKind.Utc),
                Source = AttendanceSource.Employee
            },

            // Yarım gün tatil: 7 saat çalışma - 4 saat gereklilik = 3 saat fazla mesai.
            new AttendanceRecord
            {
                EmployeeId = employeeId,
                AttendanceDate = new DateOnly(2026, 6, 4),
                CheckInAtUtc = new DateTime(2026, 6, 4, 6, 30, 0, DateTimeKind.Utc),
                CheckOutAtUtc = new DateTime(2026, 6, 4, 14, 30, 0, DateTimeKind.Utc),
                Source = AttendanceSource.Employee
            },

            // Cumartesi: 8 saat - 1 saat mola = 7 saat.
            new AttendanceRecord
            {
                EmployeeId = employeeId,
                AttendanceDate = new DateOnly(2026, 6, 6),
                CheckInAtUtc = new DateTime(2026, 6, 6, 6, 30, 0, DateTimeKind.Utc),
                CheckOutAtUtc = new DateTime(2026, 6, 6, 14, 30, 0, DateTimeKind.Utc),
                Source = AttendanceSource.Employee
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

    var login = await loginResponse.Content
        .ReadFromJsonAsync<LoginResponse>();

    Assert.NotNull(login);

    client.DefaultRequestHeaders.Authorization =
        new AuthenticationHeaderValue("Bearer", login.AccessToken);

    var response = await client.GetAsync(
        $"/admin/reports/overtime?employeeIds={employeeId}&from={from:yyyy-MM-dd}&to={to:yyyy-MM-dd}");

    Assert.Equal(HttpStatusCode.OK, response.StatusCode);

    using var document = JsonDocument.Parse(
        await response.Content.ReadAsStringAsync());

    var root = document.RootElement;
    var rows = root.GetProperty("rows");
    var summaries = root.GetProperty("summaries");

    Assert.Equal(4, rows.GetArrayLength());

    Assert.DoesNotContain(
    rows.EnumerateArray(),
    row => row.GetProperty("date").GetString() == "2026-06-02");
    Assert.Equal(1, summaries.GetArrayLength());

    Assert.Contains(
        rows.EnumerateArray(),
        row => row.GetProperty("dayType").GetString() == "Regular");

    Assert.Contains(
        rows.EnumerateArray(),
        row => row.GetProperty("dayType").GetString() == "Weekend");

    Assert.Equal(
        2,
        rows.EnumerateArray().Count(
            row => row.GetProperty("dayType").GetString() == "Holiday"));

    var regularRow = rows.EnumerateArray().Single(
    row => row.GetProperty("dayType").GetString() == "Regular");

Assert.Equal(9m, regularRow.GetProperty("workedHours").GetDecimal());
Assert.Equal(1m, regularRow.GetProperty("overtimeHours").GetDecimal());

var holidayRows = rows.EnumerateArray()
    .Where(row => row.GetProperty("dayType").GetString() == "Holiday")
    .ToList();

Assert.Contains(holidayRows, row =>
    row.GetProperty("date").GetString() == "2026-06-03" &&
    row.GetProperty("workedHours").GetDecimal() == 7m &&
    row.GetProperty("overtimeHours").GetDecimal() == 7m);

Assert.Contains(holidayRows, row =>
    row.GetProperty("date").GetString() == "2026-06-04" &&
    row.GetProperty("workedHours").GetDecimal() == 7m &&
    row.GetProperty("overtimeHours").GetDecimal() == 3m);

var weekendRow = rows.EnumerateArray().Single(
    row => row.GetProperty("dayType").GetString() == "Weekend");

Assert.Equal(7m, weekendRow.GetProperty("workedHours").GetDecimal());
Assert.Equal(7m, weekendRow.GetProperty("overtimeHours").GetDecimal());
    
    var summary = summaries[0];

    Assert.Equal(employeeId, summary.GetProperty("employeeId").GetInt32());
    Assert.Equal(1m, summary.GetProperty("regularOvertimeHours").GetDecimal());
    Assert.Equal(7m, summary.GetProperty("weekendOvertimeHours").GetDecimal());
    Assert.Equal(10m, summary.GetProperty("holidayOvertimeHours").GetDecimal());
    Assert.Equal(18m, summary.GetProperty("totalOvertimeHours").GetDecimal());
}

  [Fact]
public async Task GetOvertimeReport_WithoutAuthentication_ReturnsUnauthorized()
{
    using var client = _factory.CreateTestClient();

    var response = await client.GetAsync(
        "/admin/reports/overtime?from=2026-06-01&to=2026-06-06");

    Assert.Equal(
        HttpStatusCode.Unauthorized,
        response.StatusCode);
}

  [Fact]
public async Task GetOvertimeReport_InvalidQuery_ReturnsBadRequest()
{
    const string password = "TestPassword123!";
    var suffix = Guid.NewGuid().ToString("N");
    var now = DateTime.UtcNow;
    var adminEmail = $"admin-overtime-validation-{suffix}@example.com";

    using (var scope = _factory.CreateDbContextScope())
    {
        var db = scope.ServiceProvider
            .GetRequiredService<AttendanceDbContext>();

        var hasher = scope.ServiceProvider
            .GetRequiredService<IPasswordHasher>();

        db.Users.Add(new User
        {
            Email = adminEmail,
            PasswordHash = hasher.Hash(password),
            Role = UserRole.Admin,
            IsActive = true,
            CreatedAtUtc = now,
            UpdatedAtUtc = now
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

    var login = await loginResponse.Content
        .ReadFromJsonAsync<LoginResponse>();

    Assert.NotNull(login);

    client.DefaultRequestHeaders.Authorization =
        new AuthenticationHeaderValue("Bearer", login.AccessToken);

    var reversedDateResponse = await client.GetAsync(
        "/admin/reports/overtime?from=2026-06-10&to=2026-06-01");

    Assert.Equal(
        HttpStatusCode.BadRequest,
        reversedDateResponse.StatusCode);

    var overLimitResponse = await client.GetAsync(
        "/admin/reports/overtime?from=2025-01-01&to=2026-01-02");

    Assert.Equal(
        HttpStatusCode.BadRequest,
        overLimitResponse.StatusCode);

    var invalidEmployeeResponse = await client.GetAsync(
        "/admin/reports/overtime?employeeIds=0&from=2026-06-01&to=2026-06-06");

    Assert.Equal(
        HttpStatusCode.BadRequest,
        invalidEmployeeResponse.StatusCode);

    var missingDatesResponse = await client.GetAsync(
        "/admin/reports/overtime");

    Assert.Equal(
        HttpStatusCode.BadRequest,
        missingDatesResponse.StatusCode);
}
}
