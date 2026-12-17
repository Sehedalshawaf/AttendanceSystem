
using System;
using System.Linq;
using System.Net;
using System.Net.Http;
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
using Xunit;

namespace Attendance.Tests.Integration;

public class AdminSettingsTests : IClassFixture<AttendanceApiFactory>
{
    private readonly AttendanceApiFactory _factory;

    public AdminSettingsTests(AttendanceApiFactory factory)
    {
        _factory = factory;
    }

    private async Task<HttpClient> CreateAuthenticatedClientAsync(
        UserRole role)
    {
        var email = $"settings-{Guid.NewGuid():N}@example.com";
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
                Role = role,
                IsActive = true,
                CreatedAtUtc = now,
                UpdatedAtUtc = now
            };

            if (role == UserRole.Employee)
            {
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
            }
            else
            {
                db.Users.Add(user);
            }

            await db.SaveChangesAsync();
        }

        var client = _factory.CreateTestClient();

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

        return client;
    }

    [Fact]
    public async Task Admin_CanReadAndUpdateSettings_AndInvalidValuesAreRejected()
    {
        using var client =
            await CreateAuthenticatedClientAsync(UserRole.Admin);


        // GET: Pagination ve dört varsayılan ayarı kontrol et.
        var getResponse = await client.GetAsync(
            "/admin/settings?page=1&pageSize=10");

        Assert.Equal(HttpStatusCode.OK, getResponse.StatusCode);

        using (var json = JsonDocument.Parse(
            await getResponse.Content.ReadAsStringAsync()))
        {
            var root = json.RootElement;

            Assert.Equal(1, root.GetProperty("page").GetInt32());
            Assert.Equal(10, root.GetProperty("pageSize").GetInt32());
            Assert.Equal(4, root.GetProperty("total").GetInt32());

            var settings = root.GetProperty("items");

            Assert.Equal(JsonValueKind.Array, settings.ValueKind);
            Assert.Equal(4, settings.GetArrayLength());

            Assert.Contains(settings.EnumerateArray(), item =>
                item.GetProperty("key").GetString() == "CompanyTimeZoneId" &&
                item.GetProperty("value").GetString() == "Europe/Istanbul");

            Assert.Contains(settings.EnumerateArray(), item =>
                item.GetProperty("key").GetString() == "UnpaidBreakThresholdHours" &&
                item.GetProperty("value").GetString() == "6");

            Assert.Contains(settings.EnumerateArray(), item =>
                item.GetProperty("key").GetString() == "UnpaidBreakMinutes" &&
                item.GetProperty("value").GetString() == "60");

            Assert.Contains(settings.EnumerateArray(), item =>
                item.GetProperty("key").GetString() == "HijriAdjustment" &&
                item.GetProperty("value").GetString() == "0");
        }
        // pageSize üst sınırının 100 olduğunu kontrol et.
var maxPageSizeResponse = await client.GetAsync(
    "/admin/settings?page=1&pageSize=500");

Assert.Equal(HttpStatusCode.OK, maxPageSizeResponse.StatusCode);

using (var maxPageSizeJson = JsonDocument.Parse(
    await maxPageSizeResponse.Content.ReadAsStringAsync()))
{
    var root = maxPageSizeJson.RootElement;

    Assert.Equal(1, root.GetProperty("page").GetInt32());
    Assert.Equal(100, root.GetProperty("pageSize").GetInt32());
    Assert.Equal(4, root.GetProperty("total").GetInt32());
}

        // İkinci sayfada kayıt bulunmadığını kontrol et.
        var secondPageResponse = await client.GetAsync(
            "/admin/settings?page=2&pageSize=2");

        Assert.Equal(HttpStatusCode.OK, secondPageResponse.StatusCode);

        using (var secondPageJson = JsonDocument.Parse(
            await secondPageResponse.Content.ReadAsStringAsync()))
        {
            var root = secondPageJson.RootElement;

            Assert.Equal(2, root.GetProperty("page").GetInt32());
            Assert.Equal(2, root.GetProperty("pageSize").GetInt32());
            Assert.Equal(4, root.GetProperty("total").GetInt32());
            Assert.Equal(2, root.GetProperty("items").GetArrayLength());
        }


        // Geçerli timezone güncellemesi.
        var timezoneResponse = await client.PatchAsJsonAsync(
            "/admin/settings",
            new { key = "CompanyTimeZoneId", value = "UTC" });

        Assert.Equal(HttpStatusCode.OK, timezoneResponse.StatusCode);

        // Geçersiz timezone.
        var invalidTimezoneResponse = await client.PatchAsJsonAsync(
            "/admin/settings",
            new { key = "CompanyTimeZoneId", value = "Invalid/Timezone" });

        Assert.Equal(HttpStatusCode.BadRequest, invalidTimezoneResponse.StatusCode);

        // Sayısal ayar güncellemesi.
        var numericResponse = await client.PatchAsJsonAsync(
            "/admin/settings",
            new { key = "UnpaidBreakMinutes", value = "45" });

        Assert.Equal(HttpStatusCode.OK, numericResponse.StatusCode);

        // Geçersiz sayısal değer.
        var invalidNumericResponse = await client.PatchAsJsonAsync(
            "/admin/settings",
            new { key = "UnpaidBreakMinutes", value = "abc" });

        Assert.Equal(HttpStatusCode.BadRequest, invalidNumericResponse.StatusCode);

        // UnpaidBreakThresholdHours sayısal ayar güncellemesi.
var thresholdResponse = await client.PatchAsJsonAsync(
    "/admin/settings",
    new { key = "UnpaidBreakThresholdHours", value = "8" });

Assert.Equal(HttpStatusCode.OK, thresholdResponse.StatusCode);

// UnpaidBreakThresholdHours geçersiz sayısal değer.
var invalidThresholdResponse = await client.PatchAsJsonAsync(
    "/admin/settings",
    new { key = "UnpaidBreakThresholdHours", value = "abc" });

Assert.Equal(HttpStatusCode.BadRequest, invalidThresholdResponse.StatusCode);

        // HijriAdjustment geçerli aralık.
        var validHijriResponse = await client.PatchAsJsonAsync(
            "/admin/settings",
            new { key = "HijriAdjustment", value = "-1" });

        Assert.Equal(HttpStatusCode.OK, validHijriResponse.StatusCode);

        // HijriAdjustment aralık dışı.
        var invalidHijriResponse = await client.PatchAsJsonAsync(
            "/admin/settings",
            new { key = "HijriAdjustment", value = "3" });

        Assert.Equal(HttpStatusCode.BadRequest, invalidHijriResponse.StatusCode);

        // Bilinmeyen key.
        var unknownKeyResponse = await client.PatchAsJsonAsync(
            "/admin/settings",
            new { key = "UnknownSetting", value = "1" });

        Assert.Equal(HttpStatusCode.BadRequest, unknownKeyResponse.StatusCode);

        // Test sonunda değiştirilen değerleri varsayılana döndür.
        await client.PatchAsJsonAsync(
            "/admin/settings",
            new { key = "UnpaidBreakMinutes", value = "60" });

        await client.PatchAsJsonAsync(
            "/admin/settings",
            new { key = "HijriAdjustment", value = "0" });

        await client.PatchAsJsonAsync(
    "/admin/settings",
    new { key = "CompanyTimeZoneId", value = "Europe/Istanbul" });

    await client.PatchAsJsonAsync(
    "/admin/settings",
    new { key = "UnpaidBreakThresholdHours", value = "6" });
    }

    [Fact]
    public async Task Employee_CannotAccessAdminSettings()
    {
        using var client =
            await CreateAuthenticatedClientAsync(UserRole.Employee);

        var getResponse = await client.GetAsync("/admin/settings");

        Assert.Equal(HttpStatusCode.Forbidden, getResponse.StatusCode);

        var patchResponse = await client.PatchAsJsonAsync(
            "/admin/settings",
            new { key = "HijriAdjustment", value = "1" });

        Assert.Equal(HttpStatusCode.Forbidden, patchResponse.StatusCode);
    }
}
