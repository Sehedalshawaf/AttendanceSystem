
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
    "/admin/work-schedule");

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
        emptyRoot.GetProperty("history").EnumerateArray());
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

        // History endpoint ve current kontrolü.
        var historyResponse = await client.GetAsync(
            "/admin/work-schedule");

        Assert.Equal(HttpStatusCode.OK, historyResponse.StatusCode);

        using var json = JsonDocument.Parse(
            await historyResponse.Content.ReadAsStringAsync());

        var root = json.RootElement;

        var current = root.GetProperty("current");

        Assert.Equal(
            "2026-06-01",
            current.GetProperty("effectiveFrom").GetString());

        var history = root.GetProperty("history");

        Assert.Equal(2, history.GetArrayLength());

        Assert.Contains(
            history.EnumerateArray(),
            item => item.GetProperty("effectiveFrom").GetString()
                == "2026-01-01");

        Assert.Contains(
            history.EnumerateArray(),
            item => item.GetProperty("effectiveFrom").GetString()
                == "2026-06-01");
    }
}
