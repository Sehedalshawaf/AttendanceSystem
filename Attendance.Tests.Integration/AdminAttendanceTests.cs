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

public class AdminAttendanceTests : IClassFixture<AttendanceApiFactory>
{
    private readonly AttendanceApiFactory _factory;

    public AdminAttendanceTests(AttendanceApiFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task CreateAttendance_AsAdmin_CreatesRecordAndAudit()
    {
        var setup = await CreateUsersAndClientAsync(UserRole.Admin);
        var checkIn = new DateTime(2026, 6, 15, 6, 0, 0, DateTimeKind.Utc);

        var response = await setup.Client.PostAsJsonAsync(
            "/admin/attendance",
            new CreateAdminAttendanceRequest
            {
                EmployeeId = setup.EmployeeId,
                AttendanceDate = new DateOnly(2026, 6, 15),
                CheckInAtUtc = checkIn,
                CheckOutAtUtc = checkIn.AddHours(8),
                Notes = "Admin-created attendance"
            });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);

        var created = await response.Content.ReadFromJsonAsync<AttendanceRecord>();
        Assert.NotNull(created);
        Assert.Equal(AttendanceSource.AdminCorrection, created.Source);

        using var scope = _factory.CreateDbContextScope();
        var db = scope.ServiceProvider.GetRequiredService<AttendanceDbContext>();

        var audit = await db.AttendanceRecordAudits
            .SingleAsync(item => item.RecordId == created.Id);

        Assert.Null(audit.OldJson);
        Assert.Equal(setup.AdminUserId, audit.ChangedByUserId);
        Assert.Contains("Admin-created attendance", audit.NewJson);
    }

    [Fact]
public async Task CreateAttendance_InvalidRequiredFields_ReturnsBadRequestProblemDetails()
{
    var setup = await CreateUsersAndClientAsync(UserRole.Admin);

    var response = await setup.Client.PostAsJsonAsync(
        "/admin/attendance",
        new CreateAdminAttendanceRequest
        {
            EmployeeId = 0,
            AttendanceDate = default,
            CheckInAtUtc = default
        });

    Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

    Assert.Equal(
        "application/problem+json",
        response.Content.Headers.ContentType?.MediaType);

    using var json = JsonDocument.Parse(
        await response.Content.ReadAsStringAsync());

    Assert.True(
        json.RootElement.TryGetProperty("errors", out var errors));

    Assert.True(errors.TryGetProperty("EmployeeId", out _));
    Assert.True(errors.TryGetProperty("AttendanceDate", out _));
    Assert.True(errors.TryGetProperty("CheckInAtUtc", out _));
}

    [Fact]
    public async Task CorrectAttendance_AsAdmin_AuditsPreviousValues()
    {
        var setup = await CreateUsersAndClientAsync(UserRole.Admin);
        var originalCheckIn = new DateTime(2026, 6, 15, 6, 0, 0, DateTimeKind.Utc);

        int recordId;
        using (var scope = _factory.CreateDbContextScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AttendanceDbContext>();
            var record = new AttendanceRecord
            {
                EmployeeId = setup.EmployeeId,
                AttendanceDate = new DateOnly(2026, 6, 15),
                CheckInAtUtc = originalCheckIn,
                CheckOutAtUtc = originalCheckIn.AddHours(7),
                Source = AttendanceSource.Employee,
                Notes = "Original"
            };
            db.AttendanceRecords.Add(record);
            await db.SaveChangesAsync();
            recordId = record.Id;
        }

        var correctedCheckIn = originalCheckIn.AddMinutes(-15);
        var response = await setup.Client.PostAsJsonAsync(
            $"/admin/attendance/{recordId}/correct",
            new CorrectAttendanceRequest
            {
                CheckInAtUtc = correctedCheckIn,
                CheckOutAtUtc = originalCheckIn.AddHours(8),
                Notes = "Corrected"
            });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        using var auditScope = _factory.CreateDbContextScope();
        var auditDb = auditScope.ServiceProvider.GetRequiredService<AttendanceDbContext>();
        var audit = await auditDb.AttendanceRecordAudits
            .SingleAsync(item => item.RecordId == recordId);

        Assert.NotNull(audit.OldJson);
        Assert.Equal(setup.AdminUserId, audit.ChangedByUserId);
        using var oldValues = JsonDocument.Parse(audit.OldJson!);
        Assert.Equal(
            originalCheckIn,
            oldValues.RootElement.GetProperty("CheckInAtUtc").GetDateTime());
        Assert.Contains("Corrected", audit.NewJson);

        var updated = await auditDb.AttendanceRecords
            .AsNoTracking()
            .SingleAsync(item => item.Id == recordId);

        Assert.Equal(correctedCheckIn, updated.CheckInAtUtc);
        Assert.Equal("Corrected", updated.Notes);
        Assert.Equal(AttendanceSource.AdminCorrection, updated.Source);
    }


[Fact]
public async Task CorrectAttendance_MissingCheckIn_ReturnsBadRequestProblemDetails()
{
    var setup = await CreateUsersAndClientAsync(UserRole.Admin);

    var response = await setup.Client.PostAsJsonAsync(
        "/admin/attendance/1/correct",
        new CorrectAttendanceRequest
        {
            CheckInAtUtc = default
        });

    Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

    Assert.Equal(
        "application/problem+json",
        response.Content.Headers.ContentType?.MediaType);

    using var json = JsonDocument.Parse(
        await response.Content.ReadAsStringAsync());

    Assert.True(
        json.RootElement.TryGetProperty("errors", out _));
}


    [Fact]
    public async Task AdminAttendance_NonAdminCaller_ReturnsForbidden()
    {
        var setup = await CreateUsersAndClientAsync(UserRole.Employee);

        var response = await setup.Client.GetAsync("/admin/attendance");

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task GetAttendance_AsAdmin_FiltersByEmployeeAndDateRange()
    {
        var setup = await CreateUsersAndClientAsync(UserRole.Admin);
        using (var scope = _factory.CreateDbContextScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AttendanceDbContext>();
            db.AttendanceRecords.AddRange(
                new AttendanceRecord
                {
                    EmployeeId = setup.EmployeeId,
                    AttendanceDate = new DateOnly(2026, 6, 15),
                    CheckInAtUtc = new DateTime(2026, 6, 15, 6, 0, 0, DateTimeKind.Utc),
                    Source = AttendanceSource.Employee
                },
                new AttendanceRecord
                {
                    EmployeeId = setup.EmployeeId,
                    AttendanceDate = new DateOnly(2026, 6, 16),
                    CheckInAtUtc = new DateTime(2026, 6, 16, 6, 0, 0, DateTimeKind.Utc),
                    Source = AttendanceSource.Employee
                });
            await db.SaveChangesAsync();
        }

       var response = await setup.Client.GetAsync(
    $"/admin/attendance?employeeId={setup.EmployeeId}&from=2026-06-15&to=2026-06-15&page=1&pageSize=10");

Assert.Equal(HttpStatusCode.OK, response.StatusCode);

using var json = await JsonDocument.ParseAsync(
    await response.Content.ReadAsStreamAsync());

var root = json.RootElement;

Assert.Equal(1, root.GetProperty("page").GetInt32());
Assert.Equal(10, root.GetProperty("pageSize").GetInt32());
Assert.Equal(1, root.GetProperty("total").GetInt32());

var records = root.GetProperty("items");
Assert.Single(records.EnumerateArray());

Assert.Equal(
    "2026-06-15",
    records[0].GetProperty("attendanceDate").GetString());
    }


[Fact]
public async Task GetAttendance_PageSizeAbove100_IsCappedAt100()
{
    var setup = await CreateUsersAndClientAsync(UserRole.Admin);

    var response = await setup.Client.GetAsync(
        "/admin/attendance?page=1&pageSize=150");

    Assert.Equal(HttpStatusCode.OK, response.StatusCode);

    using var json = JsonDocument.Parse(
        await response.Content.ReadAsStringAsync());

    var root = json.RootElement;

    Assert.Equal(1, root.GetProperty("page").GetInt32());
    Assert.Equal(100, root.GetProperty("pageSize").GetInt32());

}


[Fact]
public async Task GetAttendance_InvalidDateRange_ReturnsBadRequestProblemDetails()
{
    var setup = await CreateUsersAndClientAsync(UserRole.Admin);

    var response = await setup.Client.GetAsync(
        "/admin/attendance?from=2026-06-16&to=2026-06-15");

    Assert.Equal(
        HttpStatusCode.BadRequest,
        response.StatusCode);

    Assert.Equal(
        "application/problem+json",
        response.Content.Headers.ContentType?.MediaType);

    using var json = JsonDocument.Parse(
        await response.Content.ReadAsStringAsync());

    Assert.Equal(
        "attendance.invalid-date-range",
        json.RootElement.GetProperty("code").GetString());

    Assert.Equal(
        "urn:attendance:error:attendance.invalid-date-range",
        json.RootElement.GetProperty("type").GetString());
}



    private async Task<TestSetup> CreateUsersAndClientAsync(UserRole actingRole)
    {
        var suffix = Guid.NewGuid().ToString("N");
        var adminEmail = $"admin-{suffix}@example.com";
        var employeeEmail = $"employee-{suffix}@example.com";
        const string password = "TestPassword123!";
        var now = DateTime.UtcNow;

        int adminUserId;
        int employeeId;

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

            var employeeUser = new User
            {
                Email = employeeEmail,
                PasswordHash = hasher.Hash(password),
                Role = UserRole.Employee,
                IsActive = true,
                CreatedAtUtc = now,
                UpdatedAtUtc = now
            };

            var employee = new Employee
            {
                User = employeeUser,
                FirstName = "Attendance",
                LastName = "Test",
                Code = $"EMP-T{suffix}",
                RequiredHoursPerDay = 8m,
                AnnualVacationDays = 20,
                HireDate = now,
                IsActive = true
            };

            db.Users.Add(admin);
            db.Employees.Add(employee);
            await db.SaveChangesAsync();

            adminUserId = admin.Id;
            employeeId = employee.Id;
        }

        var email = actingRole == UserRole.Admin ? adminEmail : employeeEmail;
        var client = _factory.CreateTestClient();
        var loginResponse = await client.PostAsJsonAsync(
            "/auth/login",
            new LoginRequest { Email = email, Password = password });

        Assert.Equal(HttpStatusCode.OK, loginResponse.StatusCode);
        var login = await loginResponse.Content.ReadFromJsonAsync<LoginResponse>();
        Assert.NotNull(login);

        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", login.AccessToken);

        return new TestSetup(client, adminUserId, employeeId);
    }

    private sealed record TestSetup(
        HttpClient Client,
        int AdminUserId,
        int EmployeeId);
}
