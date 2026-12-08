using System.Net.Http.Headers;
using System.Net;
using System.Net.Http.Json;
using Attendance.Application.DTOs;
using Attendance.Application.Interfaces;
using Attendance.Domain.Entities;
using Attendance.Domain.Enums;
using Attendance.Infrastructure.Persistence;
using Attendance.Tests.Integration.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Attendance.Tests.Integration;

public class AuthLoginTests : IClassFixture<AttendanceApiFactory>
{
    private readonly AttendanceApiFactory _factory;

    public AuthLoginTests(AttendanceApiFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task Login_WithValidCredentials_ReturnsAccessToken()
    {
        var email = $"login-{Guid.NewGuid():N}@example.com";
        const string password = "TestPassword123!";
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

        var response = await client.PostAsJsonAsync(
            "/auth/login",
            new LoginRequest
            {
                Email = email,
                Password = password
            });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var result = await response.Content
            .ReadFromJsonAsync<LoginResponse>();

        Assert.NotNull(result);
        Assert.False(string.IsNullOrWhiteSpace(result.AccessToken));
        Assert.Equal(3600, result.ExpiresIn);
        Assert.False(string.IsNullOrWhiteSpace(result.RefreshToken));
    }
    [Fact]
public async Task Login_WithWrongPassword_ReturnsUnauthorized()
{
    var email = $"wrong-password-{Guid.NewGuid():N}@example.com";
    const string correctPassword = "CorrectPassword123!";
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
            PasswordHash = hasher.Hash(correctPassword),
            Role = UserRole.Admin,
            IsActive = true,
            CreatedAtUtc = now,
            UpdatedAtUtc = now
        });

        await db.SaveChangesAsync();
    }

    using var client = _factory.CreateTestClient();

    var response = await client.PostAsJsonAsync(
        "/auth/login",
        new LoginRequest
        {
            Email = email,
            Password = "WrongPassword123!"
        });

    Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
}
[Fact]
public async Task Login_WithUnknownEmail_ReturnsUnauthorized()
{
    using var client = _factory.CreateTestClient();

    var response = await client.PostAsJsonAsync(
        "/auth/login",
        new LoginRequest
        {
            Email = $"unknown-{Guid.NewGuid():N}@example.com",
            Password = "TestPassword123!"
        });

    Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
}
[Fact]
public async Task Login_WithDeactivatedUser_ReturnsUnauthorized()
{
    var email = $"inactive-{Guid.NewGuid():N}@example.com";
    const string password = "TestPassword123!";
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
            IsActive = false,
            DeactivatedAtUtc = now,
            CreatedAtUtc = now,
            UpdatedAtUtc = now
        });

        await db.SaveChangesAsync();
    }

    using var client = _factory.CreateTestClient();

    var response = await client.PostAsJsonAsync(
        "/auth/login",
        new LoginRequest
        {
            Email = email,
            Password = password
        });

    Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
}
[Fact]
public async Task Me_WithValidToken_ReturnsUserClaims()
{
    var email = $"me-{Guid.NewGuid():N}@example.com";
    const string password = "TestPassword123!";
    var now = DateTime.UtcNow;
    int userId;
    int employeeId;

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

        userId = user.Id;
        employeeId = employee.Id;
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

    var loginResult = await loginResponse.Content
        .ReadFromJsonAsync<LoginResponse>();

    Assert.NotNull(loginResult);

    client.DefaultRequestHeaders.Authorization =
        new AuthenticationHeaderValue("Bearer", loginResult.AccessToken);

    var response = await client.GetAsync("/me");
    

    Assert.Equal(HttpStatusCode.OK, response.StatusCode);

    using var json = await System.Text.Json.JsonDocument.ParseAsync(
        await response.Content.ReadAsStreamAsync());

    var root = json.RootElement;

Assert.Equal("Test", root.GetProperty("firstName").GetString());
Assert.Equal("Employee", root.GetProperty("lastName").GetString());

Assert.StartsWith(
    "EMP-",
    root.GetProperty("code").GetString());

Assert.Equal(
    8m,
    root.GetProperty("requiredHoursPerDay").GetDecimal());

Assert.Equal(
    20,
    root.GetProperty("vacationBalance").GetInt32());

    using (var scope = _factory.CreateDbContextScope())
{
    var db = scope.ServiceProvider
        .GetRequiredService<AttendanceDbContext>();

    var balance = db.LeaveYearBalances
        .SingleOrDefault(b => b.EmployeeId == employeeId);

    Assert.NotNull(balance);

    Assert.Equal(20, balance.Entitlement);
    Assert.Equal(0, balance.CarriedIn);
    Assert.Equal(0, balance.ManualAdjustment);
}
}
}
