
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Attendance.Application.DTOs;
using Attendance.Application.Interfaces;
using Attendance.Domain.Entities;
using Attendance.Domain.Enums;
using Attendance.Tests.Integration.Infrastructure;
using Attendance.Infrastructure.Persistence;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace Attendance.Tests.Integration;

public class AttendanceTests : IAsyncLifetime
{
    private readonly AttendanceApiFactory _factory = new();

public Task InitializeAsync()
{
    return _factory.InitializeAsync();
}

public Task DisposeAsync()
{
    return _factory.DisposeAsync();
}

    [Fact]
    public async Task Employee_CheckInWithin60Seconds_ReturnsExistingRecord()
    {
        // Arrange: Test saatini sabitle.
        var now = SetAttendanceTestTime();

        var email = $"attendance-{Guid.NewGuid():N}@example.com";
        const string password = "TestPassword123!";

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
                CreatedAtUtc = now.UtcDateTime,
                UpdatedAtUtc = now.UtcDateTime
            };

            db.Employees.Add(new Employee
            {
                User = user,
                FirstName = "Test",
                LastName = "Employee",
                Code = $"EMP-{Guid.NewGuid():N}",
                RequiredHoursPerDay = 8m,
                AnnualVacationDays = 20,
                HireDate = now.UtcDateTime,
                IsActive = true
            });

            db.AttendanceWindowVersions.Add(
                new AttendanceWindowVersion
                {
                    EffectiveFrom = new DateOnly(2026, 12, 2),
                    DayAnchorLocalTime = new TimeOnly(4, 0),
                    CheckInOpensLocalTime = new TimeOnly(8, 0),
                    CheckInClosesLocalTime = new TimeOnly(10, 0),
                    StartLocalTime = new TimeOnly(9, 30),
                    EndLocalTime = new TimeOnly(17, 30),
                    GraceMinutes = 10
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
            new AuthenticationHeaderValue(
                "Bearer",
                login.AccessToken);

        // Act: İlk check-in.
        var firstResponse = await client.PostAsync(
            "/me/check-in",
            null);

        Assert.Equal(HttpStatusCode.OK, firstResponse.StatusCode);

        using var firstJson = JsonDocument.Parse(
            await firstResponse.Content.ReadAsStringAsync());

        var firstId = firstJson.RootElement
            .GetProperty("id")
            .GetInt32();

        var attendanceDate = firstJson.RootElement
            .GetProperty("attendanceDate")
            .GetDateTime();

        Assert.Equal(
            new DateTime(2026, 12, 5),
            attendanceDate.Date);

        // 30 saniye ilerlet.
        _factory.FakeTimeProvider.Advance(
            TimeSpan.FromSeconds(30));

        // İkinci check-in.
        var secondResponse = await client.PostAsync(
            "/me/check-in",
            null);

        Assert.Equal(HttpStatusCode.OK, secondResponse.StatusCode);

        using var secondJson = JsonDocument.Parse(
            await secondResponse.Content.ReadAsStringAsync());

        var secondId = secondJson.RootElement
            .GetProperty("id")
            .GetInt32();

        // İki isteğin de aynı kaydı döndürdüğünü doğrula.
        Assert.Equal(firstId, secondId);
    }

    [Fact]
    public async Task Employee_CheckInAfter60Seconds_ReturnsConflict()
    {
        var now = SetAttendanceTestTime();

        var email = $"attendance-{Guid.NewGuid():N}@example.com";
        const string password = "TestPassword123!";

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
                CreatedAtUtc = now.UtcDateTime,
                UpdatedAtUtc = now.UtcDateTime
            };

            db.Employees.Add(new Employee
            {
                User = user,
                FirstName = "Test",
                LastName = "Employee",
                Code = $"EMP-{Guid.NewGuid():N}",
                RequiredHoursPerDay = 8m,
                AnnualVacationDays = 20,
                HireDate = now.UtcDateTime,
                IsActive = true
            });

            db.AttendanceWindowVersions.Add(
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
            new AuthenticationHeaderValue(
                "Bearer",
                login.AccessToken);

        var firstResponse = await client.PostAsync(
            "/me/check-in",
            null);

        Assert.Equal(HttpStatusCode.OK, firstResponse.StatusCode);

        _factory.FakeTimeProvider.Advance(
            TimeSpan.FromSeconds(61));

        var secondResponse = await client.PostAsync(
            "/me/check-in",
            null);

        Assert.Equal(
    HttpStatusCode.Conflict,
    secondResponse.StatusCode);

Assert.Equal(
    "application/problem+json",
    secondResponse.Content.Headers.ContentType?.MediaType);

using var errorJson = JsonDocument.Parse(
    await secondResponse.Content.ReadAsStringAsync());

Assert.Equal(
    "check-in.duplicate",
    errorJson.RootElement.GetProperty("code").GetString());

Assert.Equal(
    "urn:attendance:error:check-in.duplicate",
    errorJson.RootElement.GetProperty("type").GetString());
    }

    [Fact]
public async Task Employee_CheckOutWithOpenRecord_ReturnsOk()
{
    // Arrange
    var now = SetAttendanceTestTime();

    var timeZone = TimeZoneInfo.FindSystemTimeZoneById("Europe/Istanbul");
    var localNow = TimeZoneInfo.ConvertTimeFromUtc(
        now.UtcDateTime, timeZone);

    var attendanceDate = DateOnly.FromDateTime(localNow);

    var email = $"attendance-{Guid.NewGuid():N}@example.com";
    const string password = "TestPassword123!";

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
            CreatedAtUtc = now.UtcDateTime,
            UpdatedAtUtc = now.UtcDateTime
        };

        var employee = new Employee
        {
            User = user,
            FirstName = "Test",
            LastName = "Employee",
            Code = $"EMP-{Guid.NewGuid():N}",
            RequiredHoursPerDay = 8m,
            AnnualVacationDays = 20,
            HireDate = now.UtcDateTime,
            IsActive = true
        };

        db.Employees.Add(employee);

        db.AttendanceWindowVersions.Add(
            new AttendanceWindowVersion
            {
                EffectiveFrom = attendanceDate,
                DayAnchorLocalTime = new TimeOnly(4, 0),
                CheckInOpensLocalTime = new TimeOnly(8, 0),
                CheckInClosesLocalTime = new TimeOnly(10, 0),
                StartLocalTime = new TimeOnly(9, 30),
                EndLocalTime = new TimeOnly(17, 30),
                GraceMinutes = 10
            });

        await db.SaveChangesAsync();

        db.AttendanceRecords.Add(new AttendanceRecord
        {
            EmployeeId = employee.Id,
            AttendanceDate = attendanceDate,
            CheckInAtUtc = now.AddHours(-1).UtcDateTime,
            CheckOutAtUtc = null,
            Source = AttendanceSource.Employee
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
        new AuthenticationHeaderValue(
            "Bearer",
            login.AccessToken);

    // Act
    var response = await client.PostAsync(
        "/me/check-out",
        null);

    // Assert
var responseBody = await response.Content.ReadAsStringAsync();

Assert.True(
    response.StatusCode == HttpStatusCode.OK,
    $"Status: {(int)response.StatusCode}\nResponse: {responseBody}");

    using var json = JsonDocument.Parse(
        await response.Content.ReadAsStringAsync());

    Assert.False(
        json.RootElement
            .GetProperty("checkOutAtUtc")
            .ValueKind == JsonValueKind.Null);

    Assert.Equal(
        attendanceDate.ToString("yyyy-MM-dd"),
        json.RootElement
            .GetProperty("attendanceDate")
            .GetDateTime()
            .ToString("yyyy-MM-dd"));
}

[Fact]
public async Task Employee_CheckOutWithoutCheckIn_ReturnsConflict()
{
    // Arrange
    var now = SetAttendanceTestTime();

    var email = $"attendance-{Guid.NewGuid():N}@example.com";
    const string password = "TestPassword123!";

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
            CreatedAtUtc = now.UtcDateTime,
            UpdatedAtUtc = now.UtcDateTime
        };

        db.Employees.Add(new Employee
        {
            User = user,
            FirstName = "Test",
            LastName = "Employee",
            Code = $"EMP-{Guid.NewGuid():N}",
            RequiredHoursPerDay = 8m,
            AnnualVacationDays = 20,
            HireDate = now.UtcDateTime,
            IsActive = true
        });

        db.AttendanceWindowVersions.Add(
            new AttendanceWindowVersion
            {
                EffectiveFrom = new DateOnly(2026, 12, 4),
                DayAnchorLocalTime = new TimeOnly(4, 0),
                CheckInOpensLocalTime = new TimeOnly(8, 0),
                CheckInClosesLocalTime = new TimeOnly(10, 0),
                StartLocalTime = new TimeOnly(9, 30),
                EndLocalTime = new TimeOnly(17, 30),
                GraceMinutes = 10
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
        new AuthenticationHeaderValue(
            "Bearer",
            login.AccessToken);

    // Act
    var response = await client.PostAsync(
        "/me/check-out",
        null);

    // Assert
Assert.Equal(
    HttpStatusCode.Conflict,
    response.StatusCode);

Assert.Equal(
    "application/problem+json",
    response.Content.Headers.ContentType?.MediaType);

var responseBody = await response.Content.ReadAsStringAsync();

using var json = JsonDocument.Parse(responseBody);

Assert.Equal(
    "check-out.no-check-in",
    json.RootElement.GetProperty("code").GetString());

Assert.Equal(
    "urn:attendance:error:check-out.no-check-in",
    json.RootElement.GetProperty("type").GetString());
}
    
[Fact]
public async Task Employee_CheckOutWithTwoOpenRecords_ClosesOlderRecord()
{
    // Arrange
    var now = SetAttendanceTestTime();
    int employeeId;

    var timeZone = TimeZoneInfo.FindSystemTimeZoneById("Europe/Istanbul");
    var localNow = TimeZoneInfo.ConvertTimeFromUtc(
        now.UtcDateTime, timeZone);

    var currentAttendanceDate = DateOnly.FromDateTime(localNow);
    var previousAttendanceDate = currentAttendanceDate.AddDays(-1);

    var email = $"attendance-{Guid.NewGuid():N}@example.com";
    const string password = "TestPassword123!";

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
            CreatedAtUtc = now.UtcDateTime,
            UpdatedAtUtc = now.UtcDateTime
        };

        var employee = new Employee
        {
            User = user,
            FirstName = "Test",
            LastName = "Employee",
            Code = $"EMP-{Guid.NewGuid():N}",
            RequiredHoursPerDay = 8m,
            AnnualVacationDays = 20,
            HireDate = now.UtcDateTime,
            IsActive = true
        };

        db.Employees.Add(employee);

        db.AttendanceWindowVersions.Add(
            new AttendanceWindowVersion
            {
                EffectiveFrom = new DateOnly(2026, 12, 1),
                DayAnchorLocalTime = new TimeOnly(4, 0),
                CheckInOpensLocalTime = new TimeOnly(8, 0),
                CheckInClosesLocalTime = new TimeOnly(10, 0),
                StartLocalTime = new TimeOnly(9, 30),
                EndLocalTime = new TimeOnly(17, 30),
                GraceMinutes = 10
            });

        await db.SaveChangesAsync();

        employeeId = employee.Id;

        db.AttendanceRecords.AddRange(
            new AttendanceRecord
            {
                EmployeeId = employee.Id,
                AttendanceDate = previousAttendanceDate,
                CheckInAtUtc = now.AddDays(-1).AddHours(-8).UtcDateTime,
                CheckOutAtUtc = null,
                Source = AttendanceSource.Employee
            },
            new AttendanceRecord
            {
                EmployeeId = employee.Id,
                AttendanceDate = currentAttendanceDate,
                CheckInAtUtc = now.AddHours(-1).UtcDateTime,
                CheckOutAtUtc = null,
                Source = AttendanceSource.Employee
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
        new AuthenticationHeaderValue(
            "Bearer",
            login.AccessToken);

    // Act
    var response = await client.PostAsync("/me/check-out", null);

    // Assert
    Assert.Equal(HttpStatusCode.OK, response.StatusCode);

    using var scopeAfter = _factory.CreateDbContextScope();

    var dbAfter = scopeAfter.ServiceProvider
        .GetRequiredService<AttendanceDbContext>();

    var olderRecord = await dbAfter.AttendanceRecords
        .FirstAsync(record =>
            record.EmployeeId == employeeId &&
            record.AttendanceDate == previousAttendanceDate);

    var currentRecord = await dbAfter.AttendanceRecords
        .FirstAsync(record =>
            record.EmployeeId == olderRecord.EmployeeId &&
            record.AttendanceDate == currentAttendanceDate);

    Assert.Equal(now.UtcDateTime, olderRecord.CheckOutAtUtc);
    Assert.Null(currentRecord.CheckOutAtUtc);
}


[Fact]
public async Task Employee_CheckOutWithPreviousDayOpenRecord_ClosesPreviousRecord()
{
    var now = SetAttendanceTestTime();
    int employeeId;

    var timeZone = TimeZoneInfo.FindSystemTimeZoneById("Europe/Istanbul");
    var localNow = TimeZoneInfo.ConvertTimeFromUtc(
        now.UtcDateTime, timeZone);

    var currentDate = DateOnly.FromDateTime(localNow);
    var previousDate = currentDate.AddDays(-1);

    var email = $"attendance-{Guid.NewGuid():N}@example.com";
    const string password = "TestPassword123!";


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
            CreatedAtUtc = now.UtcDateTime,
            UpdatedAtUtc = now.UtcDateTime
        };

        var employee = new Employee
        {
            User = user,
            FirstName = "Test",
            LastName = "Employee",
            Code = $"EMP-{Guid.NewGuid():N}",
            RequiredHoursPerDay = 8m,
            AnnualVacationDays = 20,
            HireDate = now.UtcDateTime,
            IsActive = true
        };

        db.Employees.Add(employee);

        await db.SaveChangesAsync();

        employeeId = employee.Id;

        db.AttendanceWindowVersions.Add(
            new AttendanceWindowVersion
            {
                EffectiveFrom = new DateOnly(2026, 12, 1),
                DayAnchorLocalTime = new TimeOnly(4, 0),
                CheckInOpensLocalTime = new TimeOnly(8, 0),
                CheckInClosesLocalTime = new TimeOnly(10, 0),
                StartLocalTime = new TimeOnly(9, 30),
                EndLocalTime = new TimeOnly(17, 30),
                GraceMinutes = 10
            });

        await db.SaveChangesAsync();

        employeeId = employee.Id;

        db.AttendanceRecords.Add(new AttendanceRecord
        {
            EmployeeId = employeeId,
            AttendanceDate = previousDate,
            CheckInAtUtc = now.AddHours(-8).UtcDateTime,
            CheckOutAtUtc = null,
            Source = AttendanceSource.Employee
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

    var response = await client.PostAsync("/me/check-out", null);

    Assert.Equal(HttpStatusCode.OK, response.StatusCode);

    using var scopeAfter = _factory.CreateDbContextScope();

    var dbAfter = scopeAfter.ServiceProvider
        .GetRequiredService<AttendanceDbContext>();

    var record = await dbAfter.AttendanceRecords
        .FirstAsync(item =>
            item.EmployeeId == employeeId &&
            item.AttendanceDate == previousDate);

    Assert.Equal(now.UtcDateTime, record.CheckOutAtUtc);
}
    

[Fact]
public async Task Employee_OvernightShift_CheckOutClosesMondayRecord()
{
    // Pazartesi 22:00 Türkiye saati = 19:00 UTC
    var checkInTime = new DateTimeOffset(
        2026, 12, 7, 19, 0, 0, TimeSpan.Zero);

    // Salı 06:00 Türkiye saati = 03:00 UTC
    var checkOutTime = new DateTimeOffset(
        2026, 12, 8, 3, 0, 0, TimeSpan.Zero);

    _factory.FakeTimeProvider.SetUtcNow(checkInTime);

    var email = $"attendance-{Guid.NewGuid():N}@example.com";
    const string password = "TestPassword123!";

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
            CreatedAtUtc = checkInTime.UtcDateTime,
            UpdatedAtUtc = checkInTime.UtcDateTime
        };

        var employee = new Employee
        {
            User = user,
            FirstName = "Test",
            LastName = "Employee",
            Code = $"EMP-{Guid.NewGuid():N}",
            RequiredHoursPerDay = 8m,
            AnnualVacationDays = 20,
            HireDate = checkInTime.UtcDateTime,
            IsActive = true
        };

        db.Employees.Add(employee);

        db.AttendanceWindowVersions.Add(
            new AttendanceWindowVersion
            {
                EffectiveFrom = new DateOnly(2026, 12, 7),
                DayAnchorLocalTime = new TimeOnly(4, 0),
                CheckInOpensLocalTime = new TimeOnly(8, 0),
                CheckInClosesLocalTime = new TimeOnly(23, 0),
                StartLocalTime = new TimeOnly(9, 30),
                EndLocalTime = new TimeOnly(17, 30),
                GraceMinutes = 10
            });

        await db.SaveChangesAsync();

        employeeId = employee.Id;

        db.AttendanceRecords.Add(new AttendanceRecord
        {
            EmployeeId = employeeId,
            AttendanceDate = new DateOnly(2026, 12, 7),
            CheckInAtUtc = checkInTime.UtcDateTime,
            CheckOutAtUtc = null,
            Source = AttendanceSource.Employee
        });

        await db.SaveChangesAsync();
    }

    // Saati Salı 06:00'a ilerlet.
    _factory.FakeTimeProvider.SetUtcNow(checkOutTime);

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

    var response = await client.PostAsync("/me/check-out", null);

    Assert.Equal(HttpStatusCode.OK, response.StatusCode);

    using var scopeAfter = _factory.CreateDbContextScope();

    var dbAfter = scopeAfter.ServiceProvider
        .GetRequiredService<AttendanceDbContext>();

    var record = await dbAfter.AttendanceRecords
        .FirstAsync(item => item.EmployeeId == employeeId);

    Assert.Equal(new DateOnly(2026, 12, 7), record.AttendanceDate);
    Assert.Equal(checkInTime.UtcDateTime, record.CheckInAtUtc);
    Assert.Equal(checkOutTime.UtcDateTime, record.CheckOutAtUtc);
}

  
[Fact]
public async Task Employee_TwoShiftsAcrossAnchor_CreatesTwoAttendanceRecords()
{
    // Monday 22:00 Turkey time = 19:00 UTC
    var mondayCheckIn = new DateTimeOffset(
        2026, 12, 7, 19, 0, 0, TimeSpan.Zero);

    // Tuesday 03:00 Turkey time = 00:00 UTC
    var tuesdayCheckOut = new DateTimeOffset(
        2026, 12, 8, 0, 0, 0, TimeSpan.Zero);

    // Tuesday 22:00 Turkey time = 19:00 UTC
    var tuesdayCheckIn = new DateTimeOffset(
        2026, 12, 8, 19, 0, 0, TimeSpan.Zero);

    _factory.FakeTimeProvider.SetUtcNow(mondayCheckIn);

    var email = $"attendance-{Guid.NewGuid():N}@example.com";
    const string password = "TestPassword123!";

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
            CreatedAtUtc = mondayCheckIn.UtcDateTime,
            UpdatedAtUtc = mondayCheckIn.UtcDateTime
        };

        var employee = new Employee
        {
            User = user,
            FirstName = "Test",
            LastName = "Employee",
            Code = $"EMP-{Guid.NewGuid():N}",
            RequiredHoursPerDay = 8m,
            AnnualVacationDays = 20,
            HireDate = mondayCheckIn.UtcDateTime,
            IsActive = true
        };

        db.Employees.Add(employee);

        db.AttendanceWindowVersions.Add(
            new AttendanceWindowVersion
            {
                EffectiveFrom = new DateOnly(2026, 12, 7),
                DayAnchorLocalTime = new TimeOnly(4, 0),
                CheckInOpensLocalTime = new TimeOnly(8, 0),
                CheckInClosesLocalTime = new TimeOnly(23, 0),
                StartLocalTime = new TimeOnly(9, 30),
                EndLocalTime = new TimeOnly(17, 30),
                GraceMinutes = 10
            });

        await db.SaveChangesAsync();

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

    var login = await loginResponse.Content
        .ReadFromJsonAsync<LoginResponse>();

    Assert.NotNull(login);

    client.DefaultRequestHeaders.Authorization =
        new AuthenticationHeaderValue(
            "Bearer",
            login.AccessToken);

    // 1. Monday 22:00 - Check-in
    var firstCheckInResponse = await client.PostAsync(
        "/me/check-in", null);

    Assert.Equal(
        HttpStatusCode.OK,
        firstCheckInResponse.StatusCode);

    // 2. Tuesday 03:00 - Check-out of Monday's record
    _factory.FakeTimeProvider.SetUtcNow(tuesdayCheckOut);

    var checkOutResponse = await client.PostAsync(
        "/me/check-out", null);

    Assert.Equal(
        HttpStatusCode.OK,
        checkOutResponse.StatusCode);

    // 3. Tuesday 22:00 - New Check-in
    _factory.FakeTimeProvider.SetUtcNow(tuesdayCheckIn);

    var secondCheckInResponse = await client.PostAsync(
        "/me/check-in", null);

    Assert.Equal(
        HttpStatusCode.OK,
        secondCheckInResponse.StatusCode);

    // Verify both attendance records
    using var scopeAfter = _factory.CreateDbContextScope();

    var dbAfter = scopeAfter.ServiceProvider
        .GetRequiredService<AttendanceDbContext>();

    var records = await dbAfter.AttendanceRecords
        .Where(record => record.EmployeeId == employeeId)
        .OrderBy(record => record.AttendanceDate)
        .ToListAsync();

    Assert.Equal(2, records.Count);

    Assert.Equal(
        new DateOnly(2026, 12, 7),
        records[0].AttendanceDate);

    Assert.Equal(
        mondayCheckIn.UtcDateTime,
        records[0].CheckInAtUtc);

    Assert.Equal(
        tuesdayCheckOut.UtcDateTime,
        records[0].CheckOutAtUtc);

    Assert.Equal(
        new DateOnly(2026, 12, 8),
        records[1].AttendanceDate);

    Assert.Equal(
        tuesdayCheckIn.UtcDateTime,
        records[1].CheckInAtUtc);

    Assert.Null(records[1].CheckOutAtUtc);
}

 
[Fact]
public async Task EmployeeA_CheckOut_DoesNotAffectEmployeeBRecord()
{
    // Arrange
    var now = SetAttendanceTestTime();

    var timeZone = TimeZoneInfo.FindSystemTimeZoneById("Europe/Istanbul");
    var localNow = TimeZoneInfo.ConvertTimeFromUtc(
        now.UtcDateTime, timeZone);

    var attendanceDate = DateOnly.FromDateTime(localNow);

    const string password = "TestPassword123!";
    var emailA = $"employee-a-{Guid.NewGuid():N}@example.com";
    var emailB = $"employee-b-{Guid.NewGuid():N}@example.com";

    int employeeAId;
    int employeeBId;

    using (var scope = _factory.CreateDbContextScope())
    {
        var db = scope.ServiceProvider
            .GetRequiredService<AttendanceDbContext>();

        var hasher = scope.ServiceProvider
            .GetRequiredService<IPasswordHasher>();

        var userA = new User
        {
            Email = emailA,
            PasswordHash = hasher.Hash(password),
            Role = UserRole.Employee,
            IsActive = true,
            CreatedAtUtc = now.UtcDateTime,
            UpdatedAtUtc = now.UtcDateTime
        };

        var userB = new User
        {
            Email = emailB,
            PasswordHash = hasher.Hash(password),
            Role = UserRole.Employee,
            IsActive = true,
            CreatedAtUtc = now.UtcDateTime,
            UpdatedAtUtc = now.UtcDateTime
        };

        var employeeA = new Employee
        {
            User = userA,
            FirstName = "Employee",
            LastName = "A",
            Code = $"EMP-A-{Guid.NewGuid():N}",
            RequiredHoursPerDay = 8m,
            AnnualVacationDays = 20,
            HireDate = now.UtcDateTime,
            IsActive = true
        };

        var employeeB = new Employee
        {
            User = userB,
            FirstName = "Employee",
            LastName = "B",
            Code = $"EMP-B-{Guid.NewGuid():N}",
            RequiredHoursPerDay = 8m,
            AnnualVacationDays = 20,
            HireDate = now.UtcDateTime,
            IsActive = true
        };

        db.Employees.AddRange(employeeA, employeeB);

        db.AttendanceWindowVersions.Add(
            new AttendanceWindowVersion
            {
                EffectiveFrom = attendanceDate,
                DayAnchorLocalTime = new TimeOnly(4, 0),
                CheckInOpensLocalTime = new TimeOnly(8, 0),
                CheckInClosesLocalTime = new TimeOnly(12, 0),
                StartLocalTime = new TimeOnly(9, 30),
                EndLocalTime = new TimeOnly(17, 30),
                GraceMinutes = 10
            });

        await db.SaveChangesAsync();

        employeeAId = employeeA.Id;
        employeeBId = employeeB.Id;

        db.AttendanceRecords.AddRange(
            new AttendanceRecord
            {
                EmployeeId = employeeAId,
                AttendanceDate = attendanceDate,
                CheckInAtUtc = now.AddHours(-1).UtcDateTime,
                CheckOutAtUtc = null,
                Source = AttendanceSource.Employee
            },
            new AttendanceRecord
            {
                EmployeeId = employeeBId,
                AttendanceDate = attendanceDate,
                CheckInAtUtc = now.AddHours(-1).UtcDateTime,
                CheckOutAtUtc = null,
                Source = AttendanceSource.Employee
            });

        await db.SaveChangesAsync();
    }

    // Login as Employee A
    using var client = _factory.CreateTestClient();

    var loginResponse = await client.PostAsJsonAsync(
        "/auth/login",
        new LoginRequest
        {
            Email = emailA,
            Password = password
        });

    Assert.Equal(HttpStatusCode.OK, loginResponse.StatusCode);

    var login = await loginResponse.Content
        .ReadFromJsonAsync<LoginResponse>();

    Assert.NotNull(login);

    client.DefaultRequestHeaders.Authorization =
        new AuthenticationHeaderValue(
            "Bearer",
            login.AccessToken);

    // Act: Employee A checks out
    var response = await client.PostAsync(
        "/me/check-out",
        null);

    // Assert
    Assert.Equal(HttpStatusCode.OK, response.StatusCode);

    using var scopeAfter = _factory.CreateDbContextScope();

    var dbAfter = scopeAfter.ServiceProvider
        .GetRequiredService<AttendanceDbContext>();

    var recordA = await dbAfter.AttendanceRecords
        .FirstAsync(record => record.EmployeeId == employeeAId);

    var recordB = await dbAfter.AttendanceRecords
        .FirstAsync(record => record.EmployeeId == employeeBId);

    Assert.Equal(now.UtcDateTime, recordA.CheckOutAtUtc);
    Assert.Null(recordB.CheckOutAtUtc);
}

 
[Fact]
public async Task Employee_GetAttendance_ReturnsOnlyOwnRecords()
{
    // Arrange
    var now = SetAttendanceTestTime();

    var timeZone = TimeZoneInfo.FindSystemTimeZoneById("Europe/Istanbul");
    var localNow = TimeZoneInfo.ConvertTimeFromUtc(
        now.UtcDateTime, timeZone);

    var attendanceDate = DateOnly.FromDateTime(localNow);

    const string password = "TestPassword123!";
    var emailA = $"employee-a-{Guid.NewGuid():N}@example.com";
    var emailB = $"employee-b-{Guid.NewGuid():N}@example.com";

    int employeeAId;
    int employeeBId;

    using (var scope = _factory.CreateDbContextScope())
    {
        var db = scope.ServiceProvider
            .GetRequiredService<AttendanceDbContext>();

        var hasher = scope.ServiceProvider
            .GetRequiredService<IPasswordHasher>();

        var userA = new User
        {
            Email = emailA,
            PasswordHash = hasher.Hash(password),
            Role = UserRole.Employee,
            IsActive = true,
            CreatedAtUtc = now.UtcDateTime,
            UpdatedAtUtc = now.UtcDateTime
        };

        var userB = new User
        {
            Email = emailB,
            PasswordHash = hasher.Hash(password),
            Role = UserRole.Employee,
            IsActive = true,
            CreatedAtUtc = now.UtcDateTime,
            UpdatedAtUtc = now.UtcDateTime
        };

        var employeeA = new Employee
        {
            User = userA,
            FirstName = "Employee",
            LastName = "A",
            Code = $"EMP-A-{Guid.NewGuid():N}",
            RequiredHoursPerDay = 8m,
            AnnualVacationDays = 20,
            HireDate = now.UtcDateTime,
            IsActive = true
        };

        var employeeB = new Employee
        {
            User = userB,
            FirstName = "Employee",
            LastName = "B",
            Code = $"EMP-B-{Guid.NewGuid():N}",
            RequiredHoursPerDay = 8m,
            AnnualVacationDays = 20,
            HireDate = now.UtcDateTime,
            IsActive = true
        };

        db.Employees.AddRange(employeeA, employeeB);

        db.AttendanceWindowVersions.Add(
            new AttendanceWindowVersion
            {
                EffectiveFrom = attendanceDate,
                DayAnchorLocalTime = new TimeOnly(4, 0),
                CheckInOpensLocalTime = new TimeOnly(8, 0),
                CheckInClosesLocalTime = new TimeOnly(12, 0),
                StartLocalTime = new TimeOnly(9, 30),
                EndLocalTime = new TimeOnly(17, 30),
                GraceMinutes = 10
            });

        await db.SaveChangesAsync();

        employeeAId = employeeA.Id;
        employeeBId = employeeB.Id;

        db.AttendanceRecords.AddRange(
            new AttendanceRecord
            {
                EmployeeId = employeeAId,
                AttendanceDate = attendanceDate,
                CheckInAtUtc = now.AddHours(-1).UtcDateTime,
                CheckOutAtUtc = null,
                Source = AttendanceSource.Employee
            },
            new AttendanceRecord
            {
                EmployeeId = employeeBId,
                AttendanceDate = attendanceDate,
                CheckInAtUtc = now.AddHours(-1).UtcDateTime,
                CheckOutAtUtc = null,
                Source = AttendanceSource.Employee
            });

        await db.SaveChangesAsync();
    }

    using var client = _factory.CreateTestClient();

    var loginResponse = await client.PostAsJsonAsync(
        "/auth/login",
        new LoginRequest
        {
            Email = emailA,
            Password = password
        });

    Assert.Equal(HttpStatusCode.OK, loginResponse.StatusCode);

    var login = await loginResponse.Content
        .ReadFromJsonAsync<LoginResponse>();

    Assert.NotNull(login);

    client.DefaultRequestHeaders.Authorization =
        new AuthenticationHeaderValue(
            "Bearer",
            login.AccessToken);

    // Act
    var from = attendanceDate.ToString("yyyy-MM-dd");
    var to = attendanceDate.ToString("yyyy-MM-dd");

    var response = await client.GetAsync(
        $"/me/attendance?from={from}&to={to}");

    // Assert
    Assert.Equal(HttpStatusCode.OK, response.StatusCode);

    using var json = JsonDocument.Parse(
        await response.Content.ReadAsStringAsync());

    var records = json.RootElement;

    Assert.Equal(JsonValueKind.Array, records.ValueKind);
    Assert.Single(records.EnumerateArray());

    Assert.Equal(
        employeeAId,
        records[0].GetProperty("employeeId").GetInt32());

    Assert.NotEqual(
        employeeBId,
        records[0].GetProperty("employeeId").GetInt32());
}

[Fact]
public async Task Employee_GetAttendance_InvalidDateRange_ReturnsBadRequestProblemDetails()
{
    var now = SetAttendanceTestTime();

    var email = $"attendance-{Guid.NewGuid():N}@example.com";
    const string password = "TestPassword123!";

    using (var scope = _factory.CreateDbContextScope())
    {
        var db = scope.ServiceProvider
            .GetRequiredService<AttendanceDbContext>();

        var hasher = scope.ServiceProvider
            .GetRequiredService<IPasswordHasher>();

        db.Employees.Add(new Employee
        {
            User = new User
            {
                Email = email,
                PasswordHash = hasher.Hash(password),
                Role = UserRole.Employee,
                IsActive = true,
                CreatedAtUtc = now.UtcDateTime,
                UpdatedAtUtc = now.UtcDateTime
            },
            FirstName = "Test",
            LastName = "Employee",
            Code = $"EMP-{Guid.NewGuid():N}",
            RequiredHoursPerDay = 8m,
            AnnualVacationDays = 20,
            HireDate = now.UtcDateTime,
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
        new AuthenticationHeaderValue(
            "Bearer",
            login.AccessToken);

    var response = await client.GetAsync(
        "/me/attendance?from=2026-12-10&to=2026-12-09");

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

  
[Fact]
public async Task Employee_CheckInOutsideWindow_Returns422()
{
    // Arrange
    var now = SetAttendanceTestTime();

    var timeZone = TimeZoneInfo.FindSystemTimeZoneById("Europe/Istanbul");
    var localNow = TimeZoneInfo.ConvertTimeFromUtc(
        now.UtcDateTime, timeZone);

    var attendanceDate = DateOnly.FromDateTime(localNow);

    var email = $"attendance-{Guid.NewGuid():N}@example.com";
    const string password = "TestPassword123!";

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
            CreatedAtUtc = now.UtcDateTime,
            UpdatedAtUtc = now.UtcDateTime
        };

        db.Employees.Add(new Employee
        {
            User = user,
            FirstName = "Test",
            LastName = "Employee",
            Code = $"EMP-{Guid.NewGuid():N}",
            RequiredHoursPerDay = 8m,
            AnnualVacationDays = 20,
            HireDate = now.UtcDateTime,
            IsActive = true
        });

        db.AttendanceWindowVersions.Add(
            new AttendanceWindowVersion
            {
                EffectiveFrom = attendanceDate,
                DayAnchorLocalTime = new TimeOnly(4, 0),
                CheckInOpensLocalTime = new TimeOnly(8, 0),
                CheckInClosesLocalTime = new TimeOnly(8, 30),
                StartLocalTime = new TimeOnly(9, 30),
                EndLocalTime = new TimeOnly(17, 30),
                GraceMinutes = 10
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
        new AuthenticationHeaderValue(
            "Bearer",
            login.AccessToken);

    // Act
    var response = await client.PostAsync("/me/check-in", null);

    // Assert
Assert.Equal(
    HttpStatusCode.UnprocessableEntity,
    response.StatusCode);

Assert.Equal(
    "application/problem+json",
    response.Content.Headers.ContentType?.MediaType);

using var json = JsonDocument.Parse(
    await response.Content.ReadAsStringAsync());

Assert.Equal(
    "check-in.outside-window",
    json.RootElement.GetProperty("code").GetString());

Assert.Equal(
    "urn:attendance:error:check-in.outside-window",
    json.RootElement.GetProperty("type").GetString());
}

    
[Fact]
public async Task Employee_DayShift_CheckInAndCheckOutBelongToMonday()
{
    // Monday 09:00 Turkey time = 06:00 UTC
    var checkInTime = new DateTimeOffset(
        2026, 12, 7, 6, 0, 0, TimeSpan.Zero);

    // Monday 17:00 Turkey time = 14:00 UTC
    var checkOutTime = new DateTimeOffset(
        2026, 12, 7, 14, 0, 0, TimeSpan.Zero);

    _factory.FakeTimeProvider.SetUtcNow(checkInTime);

    var email = $"attendance-{Guid.NewGuid():N}@example.com";
    const string password = "TestPassword123!";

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
            CreatedAtUtc = checkInTime.UtcDateTime,
            UpdatedAtUtc = checkInTime.UtcDateTime
        };

        var employee = new Employee
        {
            User = user,
            FirstName = "Test",
            LastName = "DayShift",
            Code = $"EMP-{Guid.NewGuid():N}",
            RequiredHoursPerDay = 8m,
            AnnualVacationDays = 20,
            HireDate = checkInTime.UtcDateTime,
            IsActive = true
        };

        db.Employees.Add(employee);

        db.AttendanceWindowVersions.Add(
            new AttendanceWindowVersion
            {
                EffectiveFrom = new DateOnly(2026, 12, 7),
                DayAnchorLocalTime = TimeOnly.MinValue,
                CheckInOpensLocalTime = new TimeOnly(8, 0),
                CheckInClosesLocalTime = new TimeOnly(10, 0),
                StartLocalTime = new TimeOnly(9, 0),
                EndLocalTime = new TimeOnly(17, 0),
                GraceMinutes = 10
            });

        await db.SaveChangesAsync();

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

    var login = await loginResponse.Content
        .ReadFromJsonAsync<LoginResponse>();

    Assert.NotNull(login);

    client.DefaultRequestHeaders.Authorization =
        new AuthenticationHeaderValue(
            "Bearer",
            login.AccessToken);

    // Monday 09:00 - Check-in
    var checkInResponse = await client.PostAsync(
        "/me/check-in", null);

    Assert.Equal(HttpStatusCode.OK, checkInResponse.StatusCode);

    // Monday 17:00 - Check-out
    _factory.FakeTimeProvider.SetUtcNow(checkOutTime);

    var checkOutResponse = await client.PostAsync(
        "/me/check-out", null);

    Assert.Equal(HttpStatusCode.OK, checkOutResponse.StatusCode);

    // Verify the attendance record
    using var scopeAfter = _factory.CreateDbContextScope();

    var dbAfter = scopeAfter.ServiceProvider
        .GetRequiredService<AttendanceDbContext>();

    var record = await dbAfter.AttendanceRecords
        .SingleAsync(item => item.EmployeeId == employeeId);

    Assert.Equal(
        new DateOnly(2026, 12, 7),
        record.AttendanceDate);

    Assert.Equal(
        checkInTime.UtcDateTime,
        record.CheckInAtUtc);

    Assert.Equal(
        checkOutTime.UtcDateTime,
        record.CheckOutAtUtc);
}




[Fact]
public async Task Employee_CheckOutWithClosedRecord_UpdatesCheckoutTime()
{
    // Arrange
    var now = SetAttendanceTestTime();

    var email = $"attendance-{Guid.NewGuid():N}@example.com";
    const string password = "TestPassword123!";

    int recordId;

    var timeZone = TimeZoneInfo.FindSystemTimeZoneById("Europe/Istanbul");
    var localNow = TimeZoneInfo.ConvertTimeFromUtc(now.UtcDateTime, timeZone);
    var attendanceDate = DateOnly.FromDateTime(localNow);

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
            CreatedAtUtc = now.UtcDateTime,
            UpdatedAtUtc = now.UtcDateTime
        };

        var employee = new Employee
        {
            User = user,
            FirstName = "Test",
            LastName = "Employee",
            Code = $"EMP-{Guid.NewGuid():N}",
            RequiredHoursPerDay = 8m,
            AnnualVacationDays = 20,
            HireDate = now.UtcDateTime,
            IsActive = true
        };

        db.Employees.Add(employee);

        db.AttendanceWindowVersions.Add(
            new AttendanceWindowVersion
            {
                EffectiveFrom = new DateOnly(2026, 12, 3),
                DayAnchorLocalTime = new TimeOnly(4, 0),
                CheckInOpensLocalTime = new TimeOnly(8, 0),
                CheckInClosesLocalTime = new TimeOnly(10, 0),
                StartLocalTime = new TimeOnly(9, 30),
                EndLocalTime = new TimeOnly(17, 30),
                GraceMinutes = 10
            });

        await db.SaveChangesAsync();

        var record = new AttendanceRecord
        {
            EmployeeId = employee.Id,
            AttendanceDate = attendanceDate,
            CheckInAtUtc = now.AddHours(-8).UtcDateTime,
            CheckOutAtUtc = now.AddHours(-1).UtcDateTime,
            Source = AttendanceSource.Employee
        };

        db.AttendanceRecords.Add(record);
        await db.SaveChangesAsync();

        recordId = record.Id;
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
        new AuthenticationHeaderValue(
            "Bearer",
            login.AccessToken);

    // Act
    _factory.FakeTimeProvider.Advance(TimeSpan.FromMinutes(1));

    var response = await client.PostAsync("/me/check-out", null);

    // Assert
Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);

using var scopeAfter = _factory.CreateDbContextScope();

var dbAfter = scopeAfter.ServiceProvider
    .GetRequiredService<AttendanceDbContext>();

var updatedRecord = await dbAfter.AttendanceRecords
    .FirstAsync(record => record.Id == recordId);

// Mevcut çıkış saati değişmemeli.
Assert.Equal(
    now.AddHours(-1).UtcDateTime,
    updatedRecord.CheckOutAtUtc);
}

    
   
[Fact]
public async Task Employee_CheckInWithSameIdempotencyKey_ReturnsOriginalResponse()
{
    var now = SetAttendanceTestTime();

    var email = $"attendance-{Guid.NewGuid():N}@example.com";
    const string password = "TestPassword123!";
    var idempotencyKey = Guid.NewGuid().ToString();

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
            CreatedAtUtc = now.UtcDateTime,
            UpdatedAtUtc = now.UtcDateTime
        };

        db.Employees.Add(new Employee
        {
            User = user,
            FirstName = "Test",
            LastName = "Employee",
            Code = $"EMP-{Guid.NewGuid():N}",
            RequiredHoursPerDay = 8m,
            AnnualVacationDays = 20,
            HireDate = now.UtcDateTime,
            IsActive = true
        });

        db.AttendanceWindowVersions.Add(new AttendanceWindowVersion
        {
            EffectiveFrom = new DateOnly(2026, 11, 30),
            DayAnchorLocalTime = new TimeOnly(4, 0),
            CheckInOpensLocalTime = new TimeOnly(8, 0),
            CheckInClosesLocalTime = new TimeOnly(12, 0),
            StartLocalTime = new TimeOnly(9, 30),
            EndLocalTime = new TimeOnly(17, 30),
            GraceMinutes = 10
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

    client.DefaultRequestHeaders.Add(
        "Idempotency-Key",
        idempotencyKey);

    var firstResponse = await client.PostAsync("/me/check-in", null);

var firstBody = await firstResponse.Content.ReadAsStringAsync();

Assert.True(
    firstResponse.StatusCode == HttpStatusCode.OK,
    $"Status: {(int)firstResponse.StatusCode}\nResponse: {firstBody}");

    _factory.FakeTimeProvider.Advance(TimeSpan.FromSeconds(90));

    var secondResponse = await client.PostAsync("/me/check-in", null);

    Assert.Equal(HttpStatusCode.OK, secondResponse.StatusCode);

    var secondBody = await secondResponse.Content.ReadAsStringAsync();

    Assert.Equal(firstBody, secondBody);
}
   
    private DateTimeOffset SetAttendanceTestTime()
{
    var minimumTime = new DateTimeOffset(
        2026, 12, 5, 6, 0, 0, TimeSpan.Zero);

    var currentTime = _factory.FakeTimeProvider.GetUtcNow();

    if (currentTime < minimumTime)
    {
        _factory.FakeTimeProvider.SetUtcNow(minimumTime);
    }
    else
    {
        _factory.FakeTimeProvider.Advance(
            TimeSpan.FromMinutes(1));
    }

    return _factory.FakeTimeProvider.GetUtcNow();
}
   
}
