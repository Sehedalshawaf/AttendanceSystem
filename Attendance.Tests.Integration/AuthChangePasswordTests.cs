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
using Xunit;

namespace Attendance.Tests.Integration;

public class AuthChangePasswordTests : IClassFixture<AttendanceApiFactory>
{
    private readonly AttendanceApiFactory _factory;

    public AuthChangePasswordTests(AttendanceApiFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task ChangePassword_RevokesAllRefreshTokens()
    {
        var email = $"change-password-{Guid.NewGuid():N}@example.com";
        const string oldPassword = "OldPassword123!";
        const string newPassword = "NewPassword123!";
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
                PasswordHash = hasher.Hash(oldPassword),
                Role = UserRole.Admin,
                IsActive = true,
                CreatedAtUtc = now,
                UpdatedAtUtc = now
            });

            await db.SaveChangesAsync();
        }

        using var client = _factory.CreateTestClient();

        async Task<LoginResponse> LoginAsync(string password)
        {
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
            return result;
        }

        var firstLogin = await LoginAsync(oldPassword);
        var secondLogin = await LoginAsync(oldPassword);

        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue(
                "Bearer", firstLogin.AccessToken);

        var invalidChangeResponse = await client.PostAsJsonAsync(
    "/auth/change-password",
    new ChangePasswordRequest
    {
        OldPassword = "",
        NewPassword = ""
    });

Assert.Equal(
    HttpStatusCode.BadRequest,
    invalidChangeResponse.StatusCode);

Assert.Equal(
    "application/problem+json",
    invalidChangeResponse.Content.Headers.ContentType?.MediaType);

using var invalidChangeJson = JsonDocument.Parse(
    await invalidChangeResponse.Content.ReadAsStringAsync());

Assert.True(
    invalidChangeJson.RootElement.TryGetProperty("errors", out _));

        var changeResponse = await client.PostAsJsonAsync(
            "/auth/change-password",
            new ChangePasswordRequest
            {
                OldPassword = oldPassword,
                NewPassword = newPassword
            });

        Assert.Equal(HttpStatusCode.NoContent, changeResponse.StatusCode);

        foreach (var token in new[]
        {
            firstLogin.RefreshToken,
            secondLogin.RefreshToken
        })
        {
            Assert.False(string.IsNullOrWhiteSpace(token));

            var refreshResponse = await client.PostAsJsonAsync(
                "/auth/refresh",
                new RefreshRequest
                {
                    RefreshToken = token!
                });

            Assert.Equal(
                HttpStatusCode.Unauthorized,
                refreshResponse.StatusCode);
        }

        var oldPasswordResponse = await client.PostAsJsonAsync(
            "/auth/login",
            new LoginRequest
            {
                Email = email,
                Password = oldPassword
            });

        Assert.Equal(
            HttpStatusCode.Unauthorized,
            oldPasswordResponse.StatusCode);

        var newLogin = await LoginAsync(newPassword);

        Assert.False(string.IsNullOrWhiteSpace(newLogin.RefreshToken));
    }
}