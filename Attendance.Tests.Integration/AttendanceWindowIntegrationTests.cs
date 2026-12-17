
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Attendance.Api.DTOs;
using Attendance.Application.DTOs;
using Attendance.Application.Interfaces;
using Attendance.Domain.Entities;
using Attendance.Domain.Enums;
using Attendance.Tests.Integration.Infrastructure;
using Attendance.Infrastructure.Persistence;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Attendance.Tests.Integration;

public class AttendanceWindowIntegrationTests
    : IClassFixture<AttendanceApiFactory>
{
    private readonly AttendanceApiFactory _factory;

    public AttendanceWindowIntegrationTests(
        AttendanceApiFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task Admin_CanCreateAndGetAttendanceWindow()
    {
        var email = $"window-admin-{Guid.NewGuid():N}@example.com";
        const string password = "AdminPassword123!";
        var now = DateTime.UtcNow;

        using (var scope = _factory.CreateDbContextScope())
        {
            var db = scope.ServiceProvider
                .GetRequiredService<AttendanceDbContext>();

            var hasher = scope.ServiceProvider
                .GetRequiredService<IPasswordHasher>();

            db.Users.Add(new User
            {
                Email = email,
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
                Email = email,
                Password = password
            });

        Assert.Equal(HttpStatusCode.OK, loginResponse.StatusCode);

        var login = await loginResponse.Content
            .ReadFromJsonAsync<LoginResponse>();

        Assert.NotNull(login);

        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", login.AccessToken);


var getResponse = await client.GetAsync(
    "/admin/attendance-window?page=1&pageSize=10");

Assert.Equal(HttpStatusCode.OK, getResponse.StatusCode);

using (var json = System.Text.Json.JsonDocument.Parse(
    await getResponse.Content.ReadAsStringAsync()))
{
    var root = json.RootElement;

    Assert.Equal(1, root.GetProperty("page").GetInt32());
    Assert.Equal(10, root.GetProperty("pageSize").GetInt32());

    Assert.True(root.GetProperty("total").GetInt32() >= 0);

    var items = root.GetProperty("items");

    Assert.Equal(
        System.Text.Json.JsonValueKind.Array,
        items.ValueKind);

    Assert.True(
        root.GetProperty("total").GetInt32() >= items.GetArrayLength());

    Assert.True(
        root.TryGetProperty("current", out _));
}


        var createResponse = await client.PostAsJsonAsync(
            "/admin/attendance-window",
            new AttendanceWindowVersion
            {
                EffectiveFrom = new DateOnly(2026, 12, 1),
                DayAnchorLocalTime = new TimeOnly(4, 0),
                CheckInOpensLocalTime = new TimeOnly(8, 0),
                CheckInClosesLocalTime = new TimeOnly(9, 0),
                StartLocalTime = new TimeOnly(9, 30),
                EndLocalTime = new TimeOnly(17, 30),
                GraceMinutes = 10
            });

        Assert.Equal(
            HttpStatusCode.Created,
            createResponse.StatusCode);

        var duplicateResponse = await client.PostAsJsonAsync(
            "/admin/attendance-window",
            new AttendanceWindowVersion
            {
                EffectiveFrom = new DateOnly(2026, 12, 1),
                DayAnchorLocalTime = new TimeOnly(4, 0),
                CheckInOpensLocalTime = new TimeOnly(8, 0),
                CheckInClosesLocalTime = new TimeOnly(9, 0),
                StartLocalTime = new TimeOnly(9, 30),
                EndLocalTime = new TimeOnly(17, 30),
                GraceMinutes = 10
            });

        Assert.Equal(
            HttpStatusCode.Conflict,
            duplicateResponse.StatusCode);

        using (var duplicateJson = System.Text.Json.JsonDocument.Parse(
            await duplicateResponse.Content.ReadAsStringAsync()))
        {
            Assert.Equal(
                "attendance-window.duplicate",
                duplicateJson.RootElement.GetProperty("code").GetString());
            Assert.Equal(
                "urn:attendance:error:attendance-window.duplicate",
                duplicateJson.RootElement.GetProperty("type").GetString());
        }

        var invalidResponse = await client.PostAsJsonAsync(
            "/admin/attendance-window",
            new AttendanceWindowVersion
            {
                EffectiveFrom = new DateOnly(2027, 1, 1),
                DayAnchorLocalTime = new TimeOnly(4, 0),
                CheckInOpensLocalTime = new TimeOnly(8, 0),
                CheckInClosesLocalTime = new TimeOnly(8, 0),
                StartLocalTime = new TimeOnly(9, 30),
                EndLocalTime = new TimeOnly(17, 30),
                GraceMinutes = 10
            });

        Assert.Equal(
            HttpStatusCode.BadRequest,
            invalidResponse.StatusCode);

        using (var invalidJson = System.Text.Json.JsonDocument.Parse(
            await invalidResponse.Content.ReadAsStringAsync()))
        {
            Assert.Equal(
                "attendance-window.invalid",
                invalidJson.RootElement.GetProperty("code").GetString());
            Assert.Equal(
                "urn:attendance:error:attendance-window.invalid",
                invalidJson.RootElement.GetProperty("type").GetString());
        }
    }

    [Fact]
    public async Task Employee_CannotAccessAdminAttendanceWindow()
    {
        var email = $"window-employee-{Guid.NewGuid():N}@example.com";
        const string password = "TestPassword123!";
        var now = DateTime.UtcNow;

        using (var scope = _factory.CreateDbContextScope())
        {
            var db = scope.ServiceProvider
                .GetRequiredService<AttendanceDbContext>();

            var hasher = scope.ServiceProvider
                .GetRequiredService<IPasswordHasher>();

            var user = new User
            {
                Email = email,
                PasswordHash = hasher.Hash(password),
                Role = UserRole.Employee,
                IsActive = true,
                CreatedAtUtc = now,
                UpdatedAtUtc = now
            };

            db.Employees.Add(new Employee
            {
                User = user,
                FirstName = "Test",
                LastName = "Employee",
                Code = $"EMP-{Guid.NewGuid():N}",
                RequiredHoursPerDay = 8m,
                AnnualVacationDays = 20,
                HireDate = now,
                IsActive = true
            });

            await db.SaveChangesAsync();
        }

        using var client = _factory.CreateTestClient();

        var loginResponse = await client.PostAsJsonAsync(
            "/auth/login",
            new LoginRequest
            {
                Email = email,
                Password = password
            });

        Assert.Equal(HttpStatusCode.OK, loginResponse.StatusCode);

        var login = await loginResponse.Content
            .ReadFromJsonAsync<LoginResponse>();

        Assert.NotNull(login);

        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", login.AccessToken);

        var getResponse = await client.GetAsync(
            "/admin/attendance-window");

        Assert.Equal(
            HttpStatusCode.Forbidden,
            getResponse.StatusCode);
    }
}
