
using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Attendance.Api.DTOs;
using Attendance.Application.DTOs;
using Attendance.Application.Interfaces;
using Attendance.Application.Services;
using Attendance.Domain.Entities;
using Attendance.Domain.Enums;
using Attendance.Infrastructure.Persistence;
using Attendance.Tests.Integration.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Attendance.Tests.Integration;

public class AdminWorkScheduleTests : IClassFixture<AttendanceApiFactory>
{
    private readonly AttendanceApiFactory _factory;

    public AdminWorkScheduleTests(AttendanceApiFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task WorkSchedule_CreatesVersions_ReturnsCorrectEffectiveScheduleAndHistory()
    {
        // Arrange: Test zamanını sabitle.
        _factory.FakeTimeProvider.SetUtcNow(
            new DateTimeOffset(2026, 7, 1, 12, 0, 0, TimeSpan.Zero));

        var now = _factory.FakeTimeProvider.GetUtcNow().UtcDateTime;

        // Admin kullanıcısı oluştur.
        var email = $"schedule-admin-{Guid.NewGuid():N}@example.com";
        const string password = "AdminPassword123!";

        int adminUserId;

        using (var scope = _factory.CreateDbContextScope())
        {
            var db = scope.ServiceProvider
                .GetRequiredService<AttendanceDbContext>();

            var hasher = scope.ServiceProvider
                .GetRequiredService<IPasswordHasher>();

                      var admin = new User
            {
                Email = email,
                PasswordHash = hasher.Hash(password),
                Role = UserRole.Admin,
                IsActive = true,
                CreatedAtUtc = now,
                UpdatedAtUtc = now
            };

            db.Users.Add(admin);
            await db.SaveChangesAsync();

            adminUserId = admin.Id;
        }

        // Admin olarak giriş yap.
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
            // Henüz takvim oluşturulmamışken GET kontrolü.
        var emptyHistoryResponse = await client.GetAsync(
    "/admin/work-schedule?page=1&pageSize=10");

Assert.Equal(
    HttpStatusCode.OK,
    emptyHistoryResponse.StatusCode);

using (var emptyJson = JsonDocument.Parse(
    await emptyHistoryResponse.Content.ReadAsStringAsync()))
{
    var emptyRoot = emptyJson.RootElement;

    Assert.Equal(
        JsonValueKind.Null,
        emptyRoot.GetProperty("current").ValueKind);

    Assert.Empty(
        emptyRoot.GetProperty("items").EnumerateArray());

    Assert.Equal(1, emptyRoot.GetProperty("page").GetInt32());
    Assert.Equal(10, emptyRoot.GetProperty("pageSize").GetInt32());
    Assert.Equal(0, emptyRoot.GetProperty("total").GetInt32());
}

Assert.Equal(
    HttpStatusCode.OK,
    emptyHistoryResponse.StatusCode);

using (var emptyJson = JsonDocument.Parse(
    await emptyHistoryResponse.Content.ReadAsStringAsync()))
{
    var emptyRoot = emptyJson.RootElement;

    Assert.Equal(
        JsonValueKind.Null,
        emptyRoot.GetProperty("current").ValueKind);

    Assert.Empty(
    emptyRoot.GetProperty("items").EnumerateArray());

Assert.Equal(1, emptyRoot.GetProperty("page").GetInt32());
Assert.Equal(10, emptyRoot.GetProperty("pageSize").GetInt32());
Assert.Equal(0, emptyRoot.GetProperty("total").GetInt32());
}

        // V1 oluştur: 1 Ocak 2026.
        var v1Response = await client.PostAsJsonAsync(
            "/admin/work-schedule",
            new WorkDayScheduleRequest
            {
                EffectiveFrom = new DateOnly(2026, 1, 1),
                Days = new List<bool>
                {
                    true, true, true, true, true, false, false
                }
            });

        Assert.Equal(HttpStatusCode.Created, v1Response.StatusCode);
        var v1 = await v1Response.Content
    .ReadFromJsonAsync<WorkDayScheduleResponse>();

Assert.NotNull(v1);
Assert.Equal(adminUserId, v1.CreatedByUserId);

        // V2 oluştur: 1 Haziran 2026.
        var v2Response = await client.PostAsJsonAsync(
            "/admin/work-schedule",
            new WorkDayScheduleRequest
            {
                EffectiveFrom = new DateOnly(2026, 6, 1),
                Days = new List<bool>
                {
                    false, true, true, true, true, true, false
                }
            });

        Assert.Equal(HttpStatusCode.Created, v2Response.StatusCode);
        var v2 = await v2Response.Content
    .ReadFromJsonAsync<WorkDayScheduleResponse>();

Assert.NotNull(v2);
Assert.Equal(adminUserId, v2.CreatedByUserId);
        // Duplicate effective date check:
var duplicateResponse = await client.PostAsJsonAsync(
    "/admin/work-schedule",
    new WorkDayScheduleRequest
    {
        EffectiveFrom = new DateOnly(2026, 6, 1),
        Days = new List<bool> { true, true, true, true, true, false, false }
    });

Assert.Equal(HttpStatusCode.Conflict, duplicateResponse.StatusCode);

using (var duplicateJson = JsonDocument.Parse(
    await duplicateResponse.Content.ReadAsStringAsync()))
{
    Assert.Equal(
        "work-schedule.duplicate",
        duplicateJson.RootElement.GetProperty("code").GetString());
    Assert.Equal(
        "urn:attendance:error:work-schedule.duplicate",
        duplicateJson.RootElement.GetProperty("type").GetString());
}

// Invalid day count check:
var invalidDaysResponse = await client.PostAsJsonAsync(
    "/admin/work-schedule",
    new WorkDayScheduleRequest
    {
        EffectiveFrom = new DateOnly(2026, 8, 1),
        Days = new List<bool> { true, true, true, true, true, false }
    });

Assert.Equal(HttpStatusCode.BadRequest, invalidDaysResponse.StatusCode);

Assert.Equal(
    "application/problem+json",
    invalidDaysResponse.Content.Headers.ContentType?.MediaType);

using var invalidDaysJson = JsonDocument.Parse(
    await invalidDaysResponse.Content.ReadAsStringAsync());

Assert.True(
    invalidDaysJson.RootElement.TryGetProperty("errors", out _));

    // Missing EffectiveFrom validation check:
var missingDateResponse = await client.PostAsJsonAsync(
    "/admin/work-schedule",
    new WorkDayScheduleRequest
    {
        Days = new List<bool>
        {
            true, true, true, true, true, false, false
        }
    });

Assert.Equal(
    HttpStatusCode.BadRequest,
    missingDateResponse.StatusCode);

Assert.Equal(
    "application/problem+json",
    missingDateResponse.Content.Headers.ContentType?.MediaType);

using var missingDateJson = JsonDocument.Parse(
    await missingDateResponse.Content.ReadAsStringAsync());

Assert.True(
    missingDateJson.RootElement.TryGetProperty("errors", out _));

        // Effective schedule helper kontrolü.
        using (var scope = _factory.CreateDbContextScope())
        {
            var service = scope.ServiceProvider
                .GetRequiredService<WorkDayScheduleService>();

            var scheduleForMarch = await service.GetEffectiveScheduleAsync(
                new DateOnly(2026, 3, 15));

            var scheduleForJuly = await service.GetEffectiveScheduleAsync(
                new DateOnly(2026, 7, 1));

            Assert.NotNull(scheduleForMarch);
            Assert.NotNull(scheduleForJuly);

            Assert.Equal(
                new DateOnly(2026, 1, 1),
                scheduleForMarch.EffectiveFrom);

            Assert.Equal(
                new DateOnly(2026, 6, 1),
                scheduleForJuly.EffectiveFrom);
        }

        // History endpoint ve pagination kontrolü.
var historyResponse = await client.GetAsync(
    "/admin/work-schedule?page=1&pageSize=1");

Assert.Equal(HttpStatusCode.OK, historyResponse.StatusCode);

using var json = JsonDocument.Parse(
    await historyResponse.Content.ReadAsStringAsync());

var root = json.RootElement;

var current = root.GetProperty("current");

Assert.Equal(
    "2026-06-01",
    current.GetProperty("effectiveFrom").GetString());

Assert.Equal(1, root.GetProperty("page").GetInt32());
Assert.Equal(1, root.GetProperty("pageSize").GetInt32());
Assert.Equal(2, root.GetProperty("total").GetInt32());

var items = root.GetProperty("items");

Assert.Single(items.EnumerateArray());

Assert.Equal(
    "2026-06-01",
    items[0].GetProperty("effectiveFrom").GetString());

// İkinci sayfa kontrolü.
var secondPageResponse = await client.GetAsync(
    "/admin/work-schedule?page=2&pageSize=1");

Assert.Equal(HttpStatusCode.OK, secondPageResponse.StatusCode);

using var secondPageJson = JsonDocument.Parse(
    await secondPageResponse.Content.ReadAsStringAsync());

var secondPageRoot = secondPageJson.RootElement;
var secondPageItems = secondPageRoot.GetProperty("items");

Assert.Equal(2, secondPageRoot.GetProperty("page").GetInt32());
Assert.Equal(1, secondPageRoot.GetProperty("pageSize").GetInt32());
Assert.Equal(2, secondPageRoot.GetProperty("total").GetInt32());

Assert.Single(secondPageItems.EnumerateArray());

Assert.Equal(
    "2026-01-01",
    secondPageItems[0].GetProperty("effectiveFrom").GetString());
    }
    [Fact]
public async Task Employee_CannotAccessAdminWorkSchedule()
{
    var email = $"employee-{Guid.NewGuid():N}@example.com";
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

        var employee = new Employee
        {
            User = user,
            FirstName = "Test",
            LastName = "Employee",
            Code = $"EMP-{Guid.NewGuid():N}",
            RequiredHoursPerDay = 8m,
            AnnualVacationDays = 20,
            HireDate = now,
            IsActive = true
        };

        db.Employees.Add(employee);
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

    var getResponse = await client.GetAsync("/admin/work-schedule");
    Assert.Equal(HttpStatusCode.Forbidden, getResponse.StatusCode);

    var postResponse = await client.PostAsJsonAsync(
        "/admin/work-schedule",
        new WorkDayScheduleRequest
        {
            EffectiveFrom = new DateOnly(2026, 9, 1),
            Days = new List<bool> { true, true, true, true, true, false, false }
        });

    Assert.Equal(HttpStatusCode.Forbidden, postResponse.StatusCode);
}
}
