using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Attendance.Application.DTOs;
using Attendance.Application.Interfaces;
using Attendance.Domain.Entities;
using Attendance.Domain.Enums;
using Attendance.Infrastructure.Persistence;
using Attendance.Tests.Integration.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace Attendance.Tests.Integration;

public class AdminEmployeeTests : IClassFixture<AttendanceApiFactory>
{
    private readonly AttendanceApiFactory _factory;

    public AdminEmployeeTests(AttendanceApiFactory factory)
    {
        _factory = factory;
    }
    [Fact]
public async Task CreateEmployee_AsAdmin_ReturnsGeneratedCode()
{
    var adminEmail = $"admin-{Guid.NewGuid():N}@example.com";
    const string adminPassword = "AdminPassword123!";
    var now = DateTime.UtcNow;

    using (var scope = _factory.CreateDbContextScope())
    {
        var db = scope.ServiceProvider
            .GetRequiredService<AttendanceDbContext>();

        var hasher = scope.ServiceProvider
            .GetRequiredService<IPasswordHasher>();

        db.Users.Add(new User
        {
            Email = adminEmail,
            PasswordHash = hasher.Hash(adminPassword),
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
            Password = adminPassword
        });

    Assert.Equal(HttpStatusCode.OK, loginResponse.StatusCode);

    var login = await loginResponse.Content
        .ReadFromJsonAsync<LoginResponse>();

    Assert.NotNull(login);

    client.DefaultRequestHeaders.Authorization =
        new AuthenticationHeaderValue("Bearer", login.AccessToken);

    var response = await client.PostAsJsonAsync(
        "/admin/employees",
        new CreateEmployeeRequest
        {
            FirstName = "Test",
            LastName = "Employee",
            Email = $"employee-{Guid.NewGuid():N}@example.com",
            Password = "EmployeePassword123!",
            RequiredHoursPerDay = 8m,
            AnnualVacationDays = 20,
            HireDate = now
        });

    Assert.Equal(HttpStatusCode.OK, response.StatusCode);

    using var json = await System.Text.Json.JsonDocument.ParseAsync(
        await response.Content.ReadAsStreamAsync());

    var code = json.RootElement.GetProperty("code").GetString();
    var employeeId = json.RootElement.GetProperty("id").GetInt32();

    Assert.Matches(@"^EMP-\d{4,}$", code!);
    using (var scope = _factory.CreateDbContextScope())
{
    var db = scope.ServiceProvider
        .GetRequiredService<AttendanceDbContext>();

    var balance = await db.LeaveYearBalances
        .SingleOrDefaultAsync(b => b.EmployeeId == employeeId);

    Assert.NotNull(balance);

    Assert.Equal(20, balance.Entitlement);
    Assert.Equal(0, balance.CarriedIn);
    Assert.Equal(0, balance.ManualAdjustment);
}
}


[Fact]
public async Task CreateEmployee_InvalidEmail_ReturnsBadRequestProblemDetails()
{
    var adminEmail = $"admin-invalid-{Guid.NewGuid():N}@example.com";
    const string adminPassword = "AdminPassword123!";
    var now = DateTime.UtcNow;

    using (var scope = _factory.CreateDbContextScope())
    {
        var db = scope.ServiceProvider
            .GetRequiredService<AttendanceDbContext>();

        var hasher = scope.ServiceProvider
            .GetRequiredService<IPasswordHasher>();

        db.Users.Add(new User
        {
            Email = adminEmail,
            PasswordHash = hasher.Hash(adminPassword),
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
            Password = adminPassword
        });

    Assert.Equal(HttpStatusCode.OK, loginResponse.StatusCode);

    var login = await loginResponse.Content
        .ReadFromJsonAsync<LoginResponse>();

    Assert.NotNull(login);

    client.DefaultRequestHeaders.Authorization =
        new AuthenticationHeaderValue("Bearer", login.AccessToken);

    var response = await client.PostAsJsonAsync(
        "/admin/employees",
        new CreateEmployeeRequest
        {
            FirstName = "Test",
            LastName = "Employee",
            Email = "invalid-email",
            Password = "EmployeePassword123!",
            RequiredHoursPerDay = 8m,
            AnnualVacationDays = 20,
            HireDate = now
        });

    Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

    Assert.Equal(
        "application/problem+json",
        response.Content.Headers.ContentType?.MediaType);

    using var json = System.Text.Json.JsonDocument.Parse(
        await response.Content.ReadAsStringAsync());

    Assert.True(
        json.RootElement.GetProperty("errors")
            .TryGetProperty("Email", out _));
}

[Fact]
public async Task GetEmployees_AsAdmin_ReturnsPaginatedList()
{
    var email = $"admin-list-{Guid.NewGuid():N}@example.com";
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

    var employeeResponse = await client.PostAsJsonAsync(
        "/admin/employees",
        new CreateEmployeeRequest
        {
            FirstName = "ListTest",
            LastName = "Employee",
            Email = $"list-{Guid.NewGuid():N}@example.com",
            Password = "EmployeePassword123!",
            RequiredHoursPerDay = 8m,
            AnnualVacationDays = 20,
            HireDate = now
        });

    Assert.Equal(HttpStatusCode.OK, employeeResponse.StatusCode);

    var response = await client.GetAsync(
        "/admin/employees?search=ListTest&active=true&page=1&pageSize=10");

    Assert.Equal(HttpStatusCode.OK, response.StatusCode);

    using var json = await System.Text.Json.JsonDocument.ParseAsync(
        await response.Content.ReadAsStreamAsync());

    var root = json.RootElement;

    Assert.True(root.GetProperty("total").GetInt32() >= 1);
    Assert.Equal(1, root.GetProperty("page").GetInt32());
    Assert.Equal(10, root.GetProperty("pageSize").GetInt32());

    var items = root.GetProperty("items");

    Assert.Contains(items.EnumerateArray(), item =>
        item.GetProperty("firstName").GetString() == "ListTest" &&
        item.GetProperty("isActive").GetBoolean());
}


[Fact]
public async Task GetEmployees_InvalidPage_ReturnsBadRequestProblemDetails()
{
    var email = $"admin-invalid-page-{Guid.NewGuid():N}@example.com";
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

    var response = await client.GetAsync(
        "/admin/employees?page=0&pageSize=10");

    Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

    Assert.Equal(
        "application/problem+json",
        response.Content.Headers.ContentType?.MediaType);

    using var json = System.Text.Json.JsonDocument.Parse(
        await response.Content.ReadAsStringAsync());

    Assert.True(
        json.RootElement.GetProperty("errors")
            .TryGetProperty("page", out _));
}

[Fact]
public async Task GetEmployees_PageSizeAbove100_IsCappedAt100()
{
    var email = $"admin-page-size-{Guid.NewGuid():N}@example.com";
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

    var response = await client.GetAsync(
        "/admin/employees?page=1&pageSize=101");

    Assert.Equal(HttpStatusCode.OK, response.StatusCode);

    using var json = System.Text.Json.JsonDocument.Parse(
        await response.Content.ReadAsStringAsync());

    Assert.Equal(
        100,
        json.RootElement.GetProperty("pageSize").GetInt32());
}


[Fact]
public async Task GetEmployeeById_AsAdmin_ReturnsEmployee()
{
    var adminEmail = $"admin-get-{Guid.NewGuid():N}@example.com";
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

    var createResponse = await client.PostAsJsonAsync(
        "/admin/employees",
        new CreateEmployeeRequest
        {
            FirstName = "GetTest",
            LastName = "Employee",
            Email = $"get-{Guid.NewGuid():N}@example.com",
            Password = "EmployeePassword123!",
            RequiredHoursPerDay = 8m,
            AnnualVacationDays = 20,
            HireDate = now
        });

    Assert.Equal(HttpStatusCode.OK, createResponse.StatusCode);

    using var createdJson = await System.Text.Json.JsonDocument.ParseAsync(
        await createResponse.Content.ReadAsStreamAsync());

    var employeeId = createdJson.RootElement
        .GetProperty("id").GetInt32();

    var response = await client.GetAsync(
        $"/admin/employees/{employeeId}");

    Assert.Equal(HttpStatusCode.OK, response.StatusCode);

    using var json = await System.Text.Json.JsonDocument.ParseAsync(
        await response.Content.ReadAsStreamAsync());

    Assert.Equal(employeeId, json.RootElement.GetProperty("id").GetInt32());
    Assert.Equal("GetTest", json.RootElement.GetProperty("firstName").GetString());
    Assert.Equal("Employee", json.RootElement.GetProperty("lastName").GetString());
}
[Fact]
public async Task UpdateEmployee_AsAdmin_UpdatesHrFields()
{
    var adminEmail = $"admin-patch-{Guid.NewGuid():N}@example.com";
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

    var createResponse = await client.PostAsJsonAsync(
        "/admin/employees",
        new CreateEmployeeRequest
        {
            FirstName = "Before",
            LastName = "Employee",
            Email = $"patch-{Guid.NewGuid():N}@example.com",
            Password = "EmployeePassword123!",
            RequiredHoursPerDay = 8m,
            AnnualVacationDays = 20,
            HireDate = now
        });

    Assert.Equal(HttpStatusCode.OK, createResponse.StatusCode);

    using var createdJson = await System.Text.Json.JsonDocument.ParseAsync(
        await createResponse.Content.ReadAsStreamAsync());

    var employeeId = createdJson.RootElement.GetProperty("id").GetInt32();
    var originalCode = createdJson.RootElement.GetProperty("code").GetString();

    var patchResponse = await client.PatchAsJsonAsync(
        $"/admin/employees/{employeeId}",
        new UpdateEmployeeRequest
        {
            FirstName = "After",
            RequiredHoursPerDay = 7m,
            AnnualVacationDays = 25
        });

    Assert.Equal(HttpStatusCode.OK, patchResponse.StatusCode);

    var getResponse = await client.GetAsync(
        $"/admin/employees/{employeeId}");

    Assert.Equal(HttpStatusCode.OK, getResponse.StatusCode);

    using var json = await System.Text.Json.JsonDocument.ParseAsync(
        await getResponse.Content.ReadAsStreamAsync());

    var employee = json.RootElement;

    Assert.Equal("After", employee.GetProperty("firstName").GetString());
    Assert.Equal("Employee", employee.GetProperty("lastName").GetString());
    Assert.Equal(7m, employee.GetProperty("requiredHoursPerDay").GetDecimal());
    Assert.Equal(25, employee.GetProperty("annualVacationDays").GetInt32());
    Assert.Equal(originalCode, employee.GetProperty("code").GetString());
}


[Fact]
public async Task ResetEmployeePassword_EmptyPassword_ReturnsBadRequestProblemDetails()
{
    var adminEmail = $"admin-empty-reset-{Guid.NewGuid():N}@example.com";
    const string adminPassword = "AdminPassword123!";
    var now = DateTime.UtcNow;

    using (var scope = _factory.CreateDbContextScope())
    {
        var db = scope.ServiceProvider
            .GetRequiredService<AttendanceDbContext>();

        var hasher = scope.ServiceProvider
            .GetRequiredService<IPasswordHasher>();

        db.Users.Add(new User
        {
            Email = adminEmail,
            PasswordHash = hasher.Hash(adminPassword),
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
            Password = adminPassword
        });

    Assert.Equal(HttpStatusCode.OK, loginResponse.StatusCode);

    var login = await loginResponse.Content
        .ReadFromJsonAsync<LoginResponse>();

    Assert.NotNull(login);

    client.DefaultRequestHeaders.Authorization =
        new AuthenticationHeaderValue("Bearer", login.AccessToken);

    var response = await client.PostAsJsonAsync(
        "/admin/employees/1/reset-password",
        new ResetEmployeePasswordRequest
        {
            NewPassword = ""
        });

    Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

    Assert.Equal(
        "application/problem+json",
        response.Content.Headers.ContentType?.MediaType);

    using var json = System.Text.Json.JsonDocument.Parse(
        await response.Content.ReadAsStringAsync());

    Assert.True(
        json.RootElement.GetProperty("errors")
            .TryGetProperty("NewPassword", out _));
}

[Fact]
public async Task ResetEmployeePassword_AsAdmin_ChangesPassword()
{
    var adminEmail = $"admin-reset-{Guid.NewGuid():N}@example.com";
    const string adminPassword = "AdminPassword123!";
    var employeeEmail = $"reset-{Guid.NewGuid():N}@example.com";
    var now = DateTime.UtcNow;

    using (var scope = _factory.CreateDbContextScope())
    {
        var db = scope.ServiceProvider
            .GetRequiredService<AttendanceDbContext>();

        var hasher = scope.ServiceProvider
            .GetRequiredService<IPasswordHasher>();

        db.Users.Add(new User
        {
            Email = adminEmail,
            PasswordHash = hasher.Hash(adminPassword),
            Role = UserRole.Admin,
            IsActive = true,
            CreatedAtUtc = now,
            UpdatedAtUtc = now
        });

        await db.SaveChangesAsync();
    }

    using var client = _factory.CreateTestClient();

    var adminLoginResponse = await client.PostAsJsonAsync(
        "/auth/login",
        new LoginRequest
        {
            Email = adminEmail,
            Password = adminPassword
        });

    Assert.Equal(HttpStatusCode.OK, adminLoginResponse.StatusCode);

    var adminLogin = await adminLoginResponse.Content
        .ReadFromJsonAsync<LoginResponse>();

    Assert.NotNull(adminLogin);

    client.DefaultRequestHeaders.Authorization =
        new AuthenticationHeaderValue("Bearer", adminLogin.AccessToken);

    var createResponse = await client.PostAsJsonAsync(
        "/admin/employees",
        new CreateEmployeeRequest
        {
            FirstName = "ResetTest",
            LastName = "Employee",
            Email = employeeEmail,
            Password = "OldPassword123!",
            RequiredHoursPerDay = 8m,
            AnnualVacationDays = 20,
            HireDate = now
        });

    Assert.Equal(HttpStatusCode.OK, createResponse.StatusCode);

    using var createdJson = await System.Text.Json.JsonDocument.ParseAsync(
        await createResponse.Content.ReadAsStreamAsync());

    var employeeId = createdJson.RootElement.GetProperty("id").GetInt32();

    client.DefaultRequestHeaders.Authorization = null;

var employeeLoginResponse = await client.PostAsJsonAsync(
    "/auth/login",
    new LoginRequest
    {
        Email = employeeEmail,
        Password = "OldPassword123!"
    });

Assert.Equal(HttpStatusCode.OK, employeeLoginResponse.StatusCode);

var employeeLogin = await employeeLoginResponse.Content
    .ReadFromJsonAsync<LoginResponse>();

Assert.NotNull(employeeLogin);

var oldRefreshToken = employeeLogin.RefreshToken;

client.DefaultRequestHeaders.Authorization =
    new AuthenticationHeaderValue("Bearer", adminLogin.AccessToken);
    var resetResponse = await client.PostAsJsonAsync(
        $"/admin/employees/{employeeId}/reset-password",
        new ResetEmployeePasswordRequest
        {
            NewPassword = "NewPassword123!"
        });

    Assert.Equal(HttpStatusCode.NoContent, resetResponse.StatusCode);

    client.DefaultRequestHeaders.Authorization = null;

    var oldLoginResponse = await client.PostAsJsonAsync(
        "/auth/login",
        new LoginRequest
        {
            Email = employeeEmail,
            Password = "OldPassword123!"
        });

    Assert.Equal(HttpStatusCode.Unauthorized, oldLoginResponse.StatusCode);

    var newLoginResponse = await client.PostAsJsonAsync(
        "/auth/login",
        new LoginRequest
        {
            Email = employeeEmail,
            Password = "NewPassword123!"
        });

    Assert.Equal(HttpStatusCode.OK, newLoginResponse.StatusCode);
    var refreshResponse = await client.PostAsJsonAsync(
    "/auth/refresh",
    new RefreshRequest
    {
        RefreshToken = oldRefreshToken!
    });

Assert.Equal(
    HttpStatusCode.Unauthorized,
    refreshResponse.StatusCode);
}
[Fact]
public async Task DeactivateEmployee_AsAdmin_PreventsLogin()
{
    var adminEmail = $"admin-deactivate-{Guid.NewGuid():N}@example.com";
    var employeeEmail = $"employee-deactivate-{Guid.NewGuid():N}@example.com";
    const string adminPassword = "AdminPassword123!";
    const string employeePassword = "EmployeePassword123!";

    using (var scope = _factory.CreateDbContextScope())
    {
        var db = scope.ServiceProvider
            .GetRequiredService<AttendanceDbContext>();

        var hasher = scope.ServiceProvider
            .GetRequiredService<IPasswordHasher>();

        db.Users.Add(new User
        {
            Email = adminEmail,
            PasswordHash = hasher.Hash(adminPassword),
            Role = UserRole.Admin,
            IsActive = true,
            CreatedAtUtc = DateTime.UtcNow,
            UpdatedAtUtc = DateTime.UtcNow
        });

        await db.SaveChangesAsync();
    }

    using var client = _factory.CreateTestClient();

    var adminResponse = await client.PostAsJsonAsync(
        "/auth/login",
        new LoginRequest
        {
            Email = adminEmail,
            Password = adminPassword
        });

    Assert.Equal(HttpStatusCode.OK, adminResponse.StatusCode);

    var adminLogin = await adminResponse.Content
        .ReadFromJsonAsync<LoginResponse>();

    Assert.NotNull(adminLogin);

    client.DefaultRequestHeaders.Authorization =
        new AuthenticationHeaderValue("Bearer", adminLogin.AccessToken);

    var createResponse = await client.PostAsJsonAsync(
        "/admin/employees",
        new CreateEmployeeRequest
        {
            FirstName = "DeactivateTest",
            LastName = "Employee",
            Email = employeeEmail,
            Password = employeePassword,
            RequiredHoursPerDay = 8m,
            AnnualVacationDays = 20,
            HireDate = DateTime.UtcNow
        });

    Assert.Equal(HttpStatusCode.OK, createResponse.StatusCode);

    using var createdJson = await System.Text.Json.JsonDocument.ParseAsync(
        await createResponse.Content.ReadAsStreamAsync());

    var employeeId = createdJson.RootElement
        .GetProperty("id").GetInt32();

    client.DefaultRequestHeaders.Authorization = null;

var employeeLoginBeforeDeactivate = await client.PostAsJsonAsync(
    "/auth/login",
    new LoginRequest
    {
        Email = employeeEmail,
        Password = employeePassword
    });

Assert.Equal(
    HttpStatusCode.OK,
    employeeLoginBeforeDeactivate.StatusCode);

var employeeLoginData = await employeeLoginBeforeDeactivate.Content
    .ReadFromJsonAsync<LoginResponse>();

Assert.NotNull(employeeLoginData);

var oldRefreshToken = employeeLoginData.RefreshToken;

client.DefaultRequestHeaders.Authorization =
    new AuthenticationHeaderValue("Bearer", adminLogin.AccessToken);
    var deactivateResponse = await client.PostAsync(
        $"/admin/employees/{employeeId}/deactivate",
        null);

    Assert.Equal(HttpStatusCode.NoContent, deactivateResponse.StatusCode);

    client.DefaultRequestHeaders.Authorization = null;

    var employeeLoginResponse = await client.PostAsJsonAsync(
        "/auth/login",
        new LoginRequest
        {
            Email = employeeEmail,
            Password = employeePassword
        });

    Assert.Equal(
        HttpStatusCode.Unauthorized,
        employeeLoginResponse.StatusCode);
    var refreshResponse = await client.PostAsJsonAsync(
    "/auth/refresh",
    new RefreshRequest
    {
        RefreshToken = oldRefreshToken!
    });

Assert.Equal(
    HttpStatusCode.Unauthorized,
    refreshResponse.StatusCode);

    using (var scope = _factory.CreateDbContextScope())
{
    var db = scope.ServiceProvider
        .GetRequiredService<AttendanceDbContext>();

    var employee = await db.Employees
        .IgnoreQueryFilters()
        .FirstAsync(e => e.Id == employeeId);

    var user = await db.Users
        .FirstAsync(u => u.Id == employee.UserId);

    Assert.False(employee.IsActive);
    Assert.False(user.IsActive);

    Assert.NotNull(employee.DeactivatedAtUtc);
    Assert.NotNull(user.DeactivatedAtUtc);
}
}
[Fact]
public async Task ReactivateEmployee_AsAdmin_AllowsLoginAgain()
{
    using var client = _factory.CreateTestClient();

    var adminEmail = $"admin-{Guid.NewGuid()}@test.com";
    var employeeEmail = $"employee-{Guid.NewGuid()}@test.com";
    const string password = "Test123!";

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
            CreatedAtUtc = DateTime.UtcNow,
            UpdatedAtUtc = DateTime.UtcNow
        });

        await db.SaveChangesAsync();
    }

    var adminLogin = await client.PostAsJsonAsync("/auth/login",
        new LoginRequest
        {
            Email = adminEmail,
            Password = password
        });

    adminLogin.EnsureSuccessStatusCode();

    var adminTokens = await adminLogin.Content
        .ReadFromJsonAsync<LoginResponse>();

    client.DefaultRequestHeaders.Authorization =
        new AuthenticationHeaderValue("Bearer", adminTokens!.AccessToken);

    var createResponse = await client.PostAsJsonAsync(
        "/admin/employees",
        new CreateEmployeeRequest
        {
            FirstName = "Reactivate",
            LastName = "Test",
            Email = employeeEmail,
            Password = password,
            RequiredHoursPerDay = 8,
            AnnualVacationDays = 14,
            HireDate = DateTime.UtcNow
        });

    createResponse.EnsureSuccessStatusCode();

    var created = await createResponse.Content
        .ReadFromJsonAsync<System.Text.Json.JsonElement>();

    var employeeId = created.GetProperty("id").GetInt32();

    var deactivateResponse = await client.PostAsync(
        $"/admin/employees/{employeeId}/deactivate", null);

    Assert.Equal(HttpStatusCode.NoContent, deactivateResponse.StatusCode);

    var blockedLogin = await client.PostAsJsonAsync("/auth/login",
        new LoginRequest
        {
            Email = employeeEmail,
            Password = password
        });

    Assert.Equal(HttpStatusCode.Unauthorized, blockedLogin.StatusCode);

    var reactivateResponse = await client.PostAsync(
        $"/admin/employees/{employeeId}/reactivate", null);

    Assert.Equal(HttpStatusCode.NoContent, reactivateResponse.StatusCode);

    var activeLogin = await client.PostAsJsonAsync("/auth/login",
        new LoginRequest
        {
            Email = employeeEmail,
            Password = password
        });

    Assert.Equal(HttpStatusCode.OK, activeLogin.StatusCode);

    using (var scope = _factory.CreateDbContextScope())
    {
        var db = scope.ServiceProvider
            .GetRequiredService<AttendanceDbContext>();

        var employee = await db.Employees
            .IgnoreQueryFilters()
            .FirstAsync(e => e.Id == employeeId);

        var user = await db.Users
            .FirstAsync(u => u.Id == employee.UserId);

        Assert.True(employee.IsActive);
        Assert.True(user.IsActive);

        Assert.Null(employee.DeactivatedAtUtc);
        Assert.Null(user.DeactivatedAtUtc);
    }
}
[Fact]
public async Task GetEmployees_AsEmployee_ReturnsForbidden()
{
    using var client = _factory.CreateTestClient();

    var email = $"employee-{Guid.NewGuid()}@test.com";
    const string password = "Test123!";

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
            Role = UserRole.Employee,
            IsActive = true,
            CreatedAtUtc = DateTime.UtcNow,
            UpdatedAtUtc = DateTime.UtcNow
        });

        await db.SaveChangesAsync();
    }

    var loginResponse = await client.PostAsJsonAsync(
        "/auth/login",
        new LoginRequest
        {
            Email = email,
            Password = password
        });

    loginResponse.EnsureSuccessStatusCode();

    var tokens = await loginResponse.Content
        .ReadFromJsonAsync<LoginResponse>();

    client.DefaultRequestHeaders.Authorization =
        new AuthenticationHeaderValue(
            "Bearer", tokens!.AccessToken);

    var response = await client.GetAsync("/admin/employees");

    Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
}
[Fact]
public async Task CreateEmployees_Concurrently_GeneratesDistinctCodes()
{
    var adminEmail = $"admin-{Guid.NewGuid():N}@example.com";
    const string password = "AdminPassword123!";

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
            CreatedAtUtc = DateTime.UtcNow,
            UpdatedAtUtc = DateTime.UtcNow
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

    loginResponse.EnsureSuccessStatusCode();

    var login = await loginResponse.Content
        .ReadFromJsonAsync<LoginResponse>();

    Assert.NotNull(login);

    client.DefaultRequestHeaders.Authorization =
        new AuthenticationHeaderValue("Bearer", login.AccessToken);

    var requests = Enumerable.Range(1, 2).Select(i =>
        client.PostAsJsonAsync(
            "/admin/employees",
            new CreateEmployeeRequest
            {
                FirstName = $"Concurrent{i}",
                LastName = "Test",
                Email = $"concurrent-{Guid.NewGuid():N}@example.com",
                Password = "EmployeePassword123!",
                RequiredHoursPerDay = 8m,
                AnnualVacationDays = 20,
                HireDate = DateTime.UtcNow
            }));

    var responses = await Task.WhenAll(requests);

    foreach (var response in responses)
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

    var codes = new List<string>();

    foreach (var response in responses)
    {
        using var json = await System.Text.Json.JsonDocument.ParseAsync(
            await response.Content.ReadAsStreamAsync());

        var code = json.RootElement.GetProperty("code").GetString();

        Assert.Matches(@"^EMP-\d{4,}$", code!);
        codes.Add(code!);
    }

    Assert.Equal(2, codes.Distinct().Count());
}
}