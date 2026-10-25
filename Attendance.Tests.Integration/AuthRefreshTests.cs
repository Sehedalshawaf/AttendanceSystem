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

public class AuthRefreshTests : IClassFixture<AttendanceApiFactory>
{
    private readonly AttendanceApiFactory _factory;

    public AuthRefreshTests(AttendanceApiFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task Refresh_RotatesToken_AndRevokesOldToken()
    {
        var email = $"refresh-{Guid.NewGuid():N}@example.com";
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
        Assert.False(string.IsNullOrWhiteSpace(loginResult.RefreshToken));

        var refreshResponse = await client.PostAsJsonAsync(
            "/auth/refresh",
            new RefreshRequest
            {
                RefreshToken = loginResult.RefreshToken!
            });

        Assert.Equal(HttpStatusCode.OK, refreshResponse.StatusCode);

        var refreshResult = await refreshResponse.Content
            .ReadFromJsonAsync<LoginResponse>();

        Assert.NotNull(refreshResult);
        Assert.False(string.IsNullOrWhiteSpace(refreshResult.AccessToken));
        Assert.False(string.IsNullOrWhiteSpace(refreshResult.RefreshToken));
        Assert.NotEqual(loginResult.RefreshToken, refreshResult.RefreshToken);

        var reusedTokenResponse = await client.PostAsJsonAsync(
            "/auth/refresh",
            new RefreshRequest
            {
                RefreshToken = loginResult.RefreshToken!
            });

        Assert.Equal(
            HttpStatusCode.Unauthorized,
            reusedTokenResponse.StatusCode);
    }
}