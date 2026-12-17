using System.Net;
using Microsoft.EntityFrameworkCore;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Attendance.Application.DTOs;
using Attendance.Application.Interfaces;
using Attendance.Domain.Entities;
using Attendance.Application.Services;
using Attendance.Domain.Enums;
using Attendance.Infrastructure.Persistence;
using Attendance.Tests.Integration.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Attendance.Tests.Integration;

public class AdminHolidayTests : IClassFixture<AttendanceApiFactory>
{
    private readonly AttendanceApiFactory _factory;

    public AdminHolidayTests(AttendanceApiFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task CreateHoliday_AsAdmin_ReturnsCreated()
    {
        var email = $"holiday-admin-{Guid.NewGuid():N}@example.com";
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

        var response = await client.PostAsJsonAsync(
            "/admin/holidays",
            new CreateHolidayRequest
            {
                Date = new DateTime(2027, 4, 23),
                Name = "Ulusal Egemenlik ve Çocuk Bayramı",
                IsHalfDay = false
            });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var invalidCreateResponse = await client.PostAsJsonAsync(
    "/admin/holidays",
    new CreateHolidayRequest
    {
        Date = DateTime.MinValue,
        Name = "Invalid Date Holiday",
        IsHalfDay = false
    });


Assert.Equal(
    HttpStatusCode.BadRequest,
    invalidCreateResponse.StatusCode);

Assert.Equal(
    "application/problem+json",
    invalidCreateResponse.Content.Headers.ContentType?.MediaType);
        var duplicateResponse = await client.PostAsJsonAsync(
    "/admin/holidays",
    new CreateHolidayRequest
    {
        Date = new DateTime(2027, 4, 23),
        Name = "Duplicate Holiday",
        IsHalfDay = false
    });

Assert.Equal(HttpStatusCode.Conflict, duplicateResponse.StatusCode);
var getResponse = await client.GetAsync("/admin/holidays?year=2027");

Assert.Equal(HttpStatusCode.OK, getResponse.StatusCode);

using var holidaysJson = await System.Text.Json.JsonDocument.ParseAsync(
    await getResponse.Content.ReadAsStreamAsync());

var holidays = holidaysJson.RootElement;

Assert.Equal(System.Text.Json.JsonValueKind.Object, holidays.ValueKind);

var items = holidays.GetProperty("items");

Assert.Equal(System.Text.Json.JsonValueKind.Array, items.ValueKind);

Assert.Contains(items.EnumerateArray(), h =>
    h.GetProperty("name").GetString() == "Ulusal Egemenlik ve Çocuk Bayramı"
    && h.GetProperty("source").GetInt32() == (int)HolidaySource.Manual);
        using (var scope = _factory.CreateDbContextScope())
{
    var db = scope.ServiceProvider
        .GetRequiredService<AttendanceDbContext>();

    var holiday = await db.Holidays
        .AsNoTracking()
        .SingleAsync(h => h.Date == new DateTime(2027, 4, 23));

    Assert.Equal("Ulusal Egemenlik ve Çocuk Bayramı", holiday.Name);
    Assert.False(holiday.IsHalfDay);
    Assert.Equal(HolidaySource.Manual, holiday.Source);
    Assert.True(holiday.CreatedByUserId > 0);
}

int holidayId;

using (var scope = _factory.CreateDbContextScope())
{
    var db = scope.ServiceProvider
        .GetRequiredService<AttendanceDbContext>();

    holidayId = await db.Holidays
        .Where(h => h.Date == new DateTime(2027, 4, 23))
        .Select(h => h.Id)
        .SingleAsync();
}
var invalidUpdateResponse = await client.PatchAsJsonAsync(
    $"/admin/holidays/{holidayId}",
    new UpdateHolidayRequest
    {
        Date = DateTime.MinValue
    });

Assert.Equal(
    HttpStatusCode.BadRequest,
    invalidUpdateResponse.StatusCode);

Assert.Equal(
    "application/problem+json",
    invalidUpdateResponse.Content.Headers.ContentType?.MediaType);

var patchResponse = await client.PatchAsJsonAsync(
    $"/admin/holidays/{holidayId}",
    new UpdateHolidayRequest
    {
        Name = "Updated Republic Holiday",
        IsHalfDay = true
    });

Assert.Equal(HttpStatusCode.OK, patchResponse.StatusCode);

var updatedHoliday = await patchResponse.Content
    .ReadFromJsonAsync<System.Text.Json.JsonElement>();

Assert.Equal(
    "Updated Republic Holiday",
    updatedHoliday.GetProperty("name").GetString());

Assert.True(
    updatedHoliday.GetProperty("isHalfDay").GetBoolean());
int generatedHolidayId;
int createdByUserId;

using (var scope = _factory.CreateDbContextScope())
{
    var db = scope.ServiceProvider
        .GetRequiredService<AttendanceDbContext>();

    var existingHoliday = await db.Holidays
        .SingleAsync(h => h.Date == new DateTime(2027, 4, 23));

    createdByUserId = existingHoliday.CreatedByUserId;

    var generatedHoliday = new Holiday
    {
        Date = new DateTime(2027, 5, 19),
        Name = "Atatürk'ü Anma, Gençlik ve Spor Bayramı",
        IsHalfDay = false,
        Source = HolidaySource.Generated,
        CreatedByUserId = createdByUserId
    };

    db.Holidays.Add(generatedHoliday);
    await db.SaveChangesAsync();

    generatedHolidayId = generatedHoliday.Id;
}

var generatedPatchResponse = await client.PatchAsJsonAsync(
    $"/admin/holidays/{generatedHolidayId}",
    new UpdateHolidayRequest
    {
        Name = "Updated Generated Holiday"
    });

Assert.Equal(HttpStatusCode.OK, generatedPatchResponse.StatusCode);

using (var scope = _factory.CreateDbContextScope())
{
    var db = scope.ServiceProvider
        .GetRequiredService<AttendanceDbContext>();

    var updatedGeneratedHoliday = await db.Holidays
        .AsNoTracking()
        .SingleAsync(h => h.Id == generatedHolidayId);

    Assert.Equal(HolidaySource.Manual, updatedGeneratedHoliday.Source);
    Assert.Equal("Updated Generated Holiday", updatedGeneratedHoliday.Name);
}
var deleteResponse = await client.DeleteAsync(
    $"/admin/holidays/{generatedHolidayId}");

Assert.Equal(HttpStatusCode.NoContent, deleteResponse.StatusCode);

// Silinen tatilin veritabanında bulunmadığını kontrol et.
using (var scope = _factory.CreateDbContextScope())
{
    var db = scope.ServiceProvider
        .GetRequiredService<AttendanceDbContext>();

    var deletedHoliday = await db.Holidays
        .AsNoTracking()
        .SingleOrDefaultAsync(h => h.Id == generatedHolidayId);

    Assert.Null(deletedHoliday);
}

// Aynı tatil tekrar silinmek istendiğinde 404 dönmeli.
var secondDeleteResponse = await client.DeleteAsync(
    $"/admin/holidays/{generatedHolidayId}");

Assert.Equal(HttpStatusCode.NotFound, secondDeleteResponse.StatusCode);
    }
    [Fact]
public async Task ImportHolidays_AsAdmin_ValidatesDuplicatesAndAtomicity()
{
    var email = $"holiday-import-{Guid.NewGuid():N}@example.com";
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

    var baseDate = DateTime.UtcNow.Date.AddDays(
        1000 + Random.Shared.Next(100000));

    // 1. Başarılı toplu kayıt
    var successfulDate1 = baseDate;
    var successfulDate2 = baseDate.AddDays(1);

    var successResponse = await client.PostAsJsonAsync(
        "/admin/holidays/import",
        new List<CreateHolidayRequest>
        {
            new CreateHolidayRequest
            {
                Date = successfulDate1,
                Name = "Import Holiday 1",
                IsHalfDay = false
            },
            new CreateHolidayRequest
            {
                Date = successfulDate2,
                Name = "Import Holiday 2",
                IsHalfDay = true
            }
        });

    Assert.Equal(HttpStatusCode.OK, successResponse.StatusCode);

    using (var scope = _factory.CreateDbContextScope())
    {
        var db = scope.ServiceProvider
            .GetRequiredService<AttendanceDbContext>();

        var importedCount = await db.Holidays
            .CountAsync(h =>
                h.Date == successfulDate1 ||
                h.Date == successfulDate2);

        Assert.Equal(2, importedCount);

        var importedHolidays = await db.Holidays
            .AsNoTracking()
            .Where(h =>
                h.Date == successfulDate1 ||
                h.Date == successfulDate2)
            .ToListAsync();

        Assert.All(importedHolidays, h =>
            Assert.Equal(HolidaySource.Manual, h.Source));
    }

    // 2. Aynı JSON listesinde tekrarlanan tarih
    var duplicateDate = baseDate.AddDays(10);
    var companionDate = baseDate.AddDays(11);

    var duplicateResponse = await client.PostAsJsonAsync(
        "/admin/holidays/import",
        new List<CreateHolidayRequest>
        {
            new CreateHolidayRequest
            {
                Date = duplicateDate,
                Name = "Duplicate Holiday 1",
                IsHalfDay = false
            },
            new CreateHolidayRequest
            {
                Date = duplicateDate,
                Name = "Duplicate Holiday 2",
                IsHalfDay = false
            },
            new CreateHolidayRequest
            {
                Date = companionDate,
                Name = "Companion Holiday",
                IsHalfDay = false
            }
        });

    Assert.Equal(
        HttpStatusCode.Conflict,
        duplicateResponse.StatusCode);

    // Çakışma olduğunda hiçbir kayıt eklenmemeli.
    using (var scope = _factory.CreateDbContextScope())
    {
        var db = scope.ServiceProvider
            .GetRequiredService<AttendanceDbContext>();

        var insertedCount = await db.Holidays
            .CountAsync(h =>
                h.Date == duplicateDate ||
                h.Date == companionDate);

        Assert.Equal(0, insertedCount);
    }

    // 3. Veritabanında zaten bulunan tarih
    var existingConflictDate = successfulDate1;
    var anotherDate = baseDate.AddDays(20);

    var existingConflictResponse = await client.PostAsJsonAsync(
        "/admin/holidays/import",
        new List<CreateHolidayRequest>
        {
            new CreateHolidayRequest
            {
                Date = existingConflictDate,
                Name = "Existing Holiday",
                IsHalfDay = false
            },
            new CreateHolidayRequest
            {
                Date = anotherDate,
                Name = "Another Holiday",
                IsHalfDay = false
            }
        });

    Assert.Equal(
        HttpStatusCode.Conflict,
        existingConflictResponse.StatusCode);

    // Mevcut tarih çakışmasında diğer kayıt da eklenmemeli.
    using (var scope = _factory.CreateDbContextScope())
    {
        var db = scope.ServiceProvider
            .GetRequiredService<AttendanceDbContext>();

        var anotherHoliday = await db.Holidays
            .AsNoTracking()
            .SingleOrDefaultAsync(h => h.Date == anotherDate);

        Assert.Null(anotherHoliday);
    }
}
    
[Fact]
public async Task GenerateHolidays_AsAdmin_ChecksIdempotencyAndPreservesManualHolidays()
{
    const int year = 2037;

    var email = $"holiday-generate-{Guid.NewGuid():N}@example.com";
    const string password = "AdminPassword123!";
    var now = DateTime.UtcNow;

    int userId;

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

        userId = admin.Id;

        // Önceki test çalıştırmalarından kalan kayıtları temizle.
        var oldHolidays = await db.Holidays
            .Where(h => h.Date.Year == year)
            .ToListAsync();

        db.Holidays.RemoveRange(oldHolidays);

        await db.SaveChangesAsync();

        // Generator tarafından üretilmeyecek bir Manual kayıt ekle.
        db.Holidays.Add(new Holiday
        {
            Date = new DateTime(year, 2, 1),
            Name = "Manual Test Holiday",
            IsHalfDay = false,
            Source = HolidaySource.Manual,
            CreatedByUserId = userId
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

    // 1. İlk generate işlemi başarılı olmalı.
    var generateResponse = await client.PostAsync(
        $"/admin/holidays/generate?year={year}&force=false",
        null);

    Assert.Equal(HttpStatusCode.OK, generateResponse.StatusCode);

    var generated = await generateResponse.Content
        .ReadFromJsonAsync<List<System.Text.Json.JsonElement>>();

    Assert.NotNull(generated);
    Assert.NotEmpty(generated);

    Assert.All(generated, holiday =>
        Assert.Equal(
            (int)HolidaySource.Generated,
            holiday.GetProperty("source").GetInt32()));

    // 2. İkinci generate işlemi force=false ile 409 dönmeli.
    var secondGenerateResponse = await client.PostAsync(
        $"/admin/holidays/generate?year={year}&force=false",
        null);

    Assert.Equal(
        HttpStatusCode.Conflict,
        secondGenerateResponse.StatusCode);

    Assert.Equal(
    "application/problem+json",
    secondGenerateResponse.Content.Headers.ContentType?.MediaType);

using var errorJson = System.Text.Json.JsonDocument.Parse(
    await secondGenerateResponse.Content.ReadAsStringAsync());

Assert.Equal(
    "holiday.generated-exists",
    errorJson.RootElement.GetProperty("code").GetString());

Assert.Equal(
    "urn:attendance:error:holiday.generated-exists",
    errorJson.RootElement.GetProperty("type").GetString());

    // 3. Generated bir tatili düzenleyerek Manual'a dönüştür.
    int generatedHolidayId;

    using (var scope = _factory.CreateDbContextScope())
    {
        var db = scope.ServiceProvider
            .GetRequiredService<AttendanceDbContext>();

        generatedHolidayId = await db.Holidays
            .Where(h =>
                h.Date.Year == year &&
                h.Source == HolidaySource.Generated)
            .Select(h => h.Id)
            .FirstAsync();
    }

    var patchResponse = await client.PatchAsJsonAsync(
        $"/admin/holidays/{generatedHolidayId}",
        new UpdateHolidayRequest
        {
            Name = "Manually Updated Holiday"
        });

    Assert.Equal(HttpStatusCode.OK, patchResponse.StatusCode);

    // 4. force=true yalnızca Generated kayıtları yenilemeli.
    var forceResponse = await client.PostAsync(
        $"/admin/holidays/generate?year={year}&force=true",
        null);

    Assert.Equal(HttpStatusCode.OK, forceResponse.StatusCode);

    // 5. Manual kayıtlar korunmalı.
    using (var scope = _factory.CreateDbContextScope())
    {
        var db = scope.ServiceProvider
            .GetRequiredService<AttendanceDbContext>();

        var manualHoliday = await db.Holidays
            .AsNoTracking()
            .SingleAsync(h =>
                h.Date == new DateTime(year, 2, 1));

        Assert.Equal(
            HolidaySource.Manual,
            manualHoliday.Source);

        Assert.Equal(
            "Manual Test Holiday",
            manualHoliday.Name);

        var promotedHoliday = await db.Holidays
            .AsNoTracking()
            .SingleAsync(h => h.Id == generatedHolidayId);

        Assert.Equal(
            HolidaySource.Manual,
            promotedHoliday.Source);

        Assert.Equal(
            "Manually Updated Holiday",
            promotedHoliday.Name);

        // Force sonrasında yeni Generated kayıtlar bulunmalı.
        var remainingGeneratedCount = await db.Holidays
            .CountAsync(h =>
                h.Date.Year == year &&
                h.Source == HolidaySource.Generated);

        Assert.True(remainingGeneratedCount > 0);
    }
}
[Fact]
public async Task GenerateHolidays_UsesHijriAdjustmentFromAppSettings()
{
    const int year = 2038;
    const string password = "AdminPassword123!";

    var email = $"holiday-adjustment-{Guid.NewGuid():N}@example.com";
    var now = DateTime.UtcNow;

    using var scope = _factory.CreateDbContextScope();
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

    var oldHolidays = await db.Holidays
        .Where(h => h.Date.Year == year)
        .ToListAsync();

    db.Holidays.RemoveRange(oldHolidays);

    var setting = await db.AppSettings
        .SingleAsync(s => s.Key == "HijriAdjustment");

    var originalValue = setting.Value;
    setting.Value = "1";

    await db.SaveChangesAsync();

    try
    {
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

        var response = await client.PostAsync(
            $"/admin/holidays/generate?year={year}&force=true",
            null);

       var errorContent = await response.Content.ReadAsStringAsync();

Assert.Equal(
    HttpStatusCode.Conflict,
    response.StatusCode);

Assert.Contains("2038-10-28", errorContent);

        
    }
    finally
    {
        setting.Value = originalValue;

        var testHolidays = await db.Holidays
            .Where(h => h.Date.Year == year)
            .ToListAsync();

        db.Holidays.RemoveRange(testHolidays);
        await db.SaveChangesAsync();
    }
}


}
