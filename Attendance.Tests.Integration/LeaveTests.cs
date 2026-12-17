using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Attendance.Application.DTOs;
using Attendance.Application.Interfaces;
using Attendance.Domain.Entities;
using Attendance.Domain.Enums;
using Attendance.Infrastructure.Persistence;
using Attendance.Tests.Integration.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;
using Attendance.Application.Leaves;

public class LeaveTests : IClassFixture<AttendanceApiFactory>
{
    private readonly AttendanceApiFactory _factory;

    public LeaveTests(AttendanceApiFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task SubmitAndApproveVacationLeave_ReducesBalance()
    {
        var adminEmail = $"admin-{Guid.NewGuid():N}@example.com";
        var employeeEmail = $"employee-{Guid.NewGuid():N}@example.com";

        const string adminPassword = "AdminPassword123!";
        const string employeePassword = "EmployeePassword123!";

        var now = new DateTime(2026, 7, 1, 12, 0, 0, DateTimeKind.Utc);
        var leaveDate = new DateOnly(2026, 7, 6);

        using (var scope = _factory.CreateDbContextScope())
        {
            var db = scope.ServiceProvider
                .GetRequiredService<AttendanceDbContext>();

            var hasher = scope.ServiceProvider
                .GetRequiredService<IPasswordHasher>();

            var admin = new User
            {
                Email = adminEmail,
                PasswordHash = hasher.Hash(adminPassword),
                Role = UserRole.Admin,
                IsActive = true,
                CreatedAtUtc = now,
                UpdatedAtUtc = now
            };

            db.Users.Add(admin);
            await db.SaveChangesAsync();

            var schedule = new WorkDayScheduleVersion
            {
                EffectiveFrom = new DateOnly(2026, 1, 1),
                CreatedByUserId = admin.Id,
                CreatedAtUtc = now,
                Days = Enumerable.Range(0, 7)
                    .Select(day => new WorkDayScheduleDay
                    {
                        DayOfWeek = (byte)day,
                        IsWorkDay = day >= 1 && day <= 5
                    })
                    .ToList()
            };

            db.WorkDayScheduleVersions.Add(schedule);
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
            new AuthenticationHeaderValue(
                "Bearer", adminLogin.AccessToken);

        var createEmployeeResponse = await client.PostAsJsonAsync(
            "/admin/employees",
            new CreateEmployeeRequest
            {
                FirstName = "Leave",
                LastName = "Test",
                Email = employeeEmail,
                Password = employeePassword,
                RequiredHoursPerDay = 8m,
                AnnualVacationDays = 20,
                HireDate = now
            });

        Assert.Equal(
            HttpStatusCode.OK,
            createEmployeeResponse.StatusCode);

        client.DefaultRequestHeaders.Authorization = null;

        var employeeLoginResponse = await client.PostAsJsonAsync(
            "/auth/login",
            new LoginRequest
            {
                Email = employeeEmail,
                Password = employeePassword
            });

        Assert.Equal(HttpStatusCode.OK, employeeLoginResponse.StatusCode);

        var employeeLogin = await employeeLoginResponse.Content
            .ReadFromJsonAsync<LoginResponse>();

        Assert.NotNull(employeeLogin);

        var employeeAccessToken = employeeLogin.AccessToken;

        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue(
                "Bearer", employeeLogin.AccessToken);

        var leaveResponse = await client.PostAsJsonAsync(
            "/me/leaves",
            new CreateLeaveRequest
            {
                StartDate = leaveDate,
                EndDate = leaveDate,
                Type = LeaveType.Vacation,
                Reason = "Integration test"
            });

        Assert.Equal(HttpStatusCode.Created, leaveResponse.StatusCode);

        var leave = await leaveResponse.Content
            .ReadFromJsonAsync<LeaveResponse>();

        Assert.NotNull(leave);
        Assert.Equal(LeaveStatus.Pending, leave.Status);

        // Admin izin listesinin sayfalama kontrolü.
client.DefaultRequestHeaders.Authorization =
    new AuthenticationHeaderValue(
        "Bearer", adminLogin.AccessToken);

var adminLeavesResponse = await client.GetAsync(
    "/admin/leaves?page=1&pageSize=10");

Assert.Equal(
    HttpStatusCode.OK,
    adminLeavesResponse.StatusCode);

using var adminLeavesJson = System.Text.Json.JsonDocument.Parse(
    await adminLeavesResponse.Content.ReadAsStringAsync());

var adminLeavesRoot = adminLeavesJson.RootElement;

Assert.Equal(1, adminLeavesRoot.GetProperty("page").GetInt32());
Assert.Equal(10, adminLeavesRoot.GetProperty("pageSize").GetInt32());
Assert.Equal(1, adminLeavesRoot.GetProperty("total").GetInt32());
Assert.Single(adminLeavesRoot.GetProperty("items").EnumerateArray());

// pageSize üst sınırı kontrolü.
var cappedLeavesResponse = await client.GetAsync(
    "/admin/leaves?page=1&pageSize=150");

Assert.Equal(
    HttpStatusCode.OK,
    cappedLeavesResponse.StatusCode);

using var cappedLeavesJson = System.Text.Json.JsonDocument.Parse(
    await cappedLeavesResponse.Content.ReadAsStringAsync());

var cappedLeavesRoot = cappedLeavesJson.RootElement;

Assert.Equal(1, cappedLeavesRoot.GetProperty("page").GetInt32());
Assert.Equal(100, cappedLeavesRoot.GetProperty("pageSize").GetInt32());
Assert.Equal(1, cappedLeavesRoot.GetProperty("total").GetInt32());
Assert.Single(cappedLeavesRoot.GetProperty("items").EnumerateArray());

// Status filtresinin sayfalama ile birlikte çalışması.
var filteredLeavesResponse = await client.GetAsync(
    "/admin/leaves?status=Pending&employeeId=" +
    leave.EmployeeId +
    "&page=1&pageSize=10");

Assert.Equal(
    HttpStatusCode.OK,
    filteredLeavesResponse.StatusCode);

using var filteredLeavesJson = System.Text.Json.JsonDocument.Parse(
    await filteredLeavesResponse.Content.ReadAsStringAsync());

var filteredLeavesRoot = filteredLeavesJson.RootElement;

Assert.Equal(1, filteredLeavesRoot.GetProperty("page").GetInt32());
Assert.Equal(10, filteredLeavesRoot.GetProperty("pageSize").GetInt32());
Assert.Equal(1, filteredLeavesRoot.GetProperty("total").GetInt32());
Assert.Single(filteredLeavesRoot.GetProperty("items").EnumerateArray());

// Çalışan işlemlerine devam etmek için token'ı geri yükle.
client.DefaultRequestHeaders.Authorization =
    new AuthenticationHeaderValue(
        "Bearer", employeeAccessToken);



        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue(
                "Bearer", adminLogin.AccessToken);

        var approveResponse = await client.PostAsync(
            $"/admin/leaves/{leave.Id}/approve",
            null);

        Assert.Equal(HttpStatusCode.OK, approveResponse.StatusCode);

        client.DefaultRequestHeaders.Authorization =
    new AuthenticationHeaderValue(
        "Bearer", employeeAccessToken);

var meResponse = await client.GetAsync("/me");


Assert.Equal(HttpStatusCode.OK, meResponse.StatusCode);

var meJson = await meResponse.Content
    .ReadFromJsonAsync<System.Text.Json.JsonElement>();

Assert.Equal(
    19,
    meJson.GetProperty("vacationBalance").GetInt32());

   // İkinci izin talebi: Admin tarafından reddedilecek.
var rejectedLeaveResponse = await client.PostAsJsonAsync(
    "/me/leaves",
    new CreateLeaveRequest
    {
        StartDate = new DateOnly(2026, 7, 7),
        EndDate = new DateOnly(2026, 7, 7),
        Type = LeaveType.Vacation,
        Reason = "Rejected leave test"
    });

Assert.Equal(
    HttpStatusCode.Created,
    rejectedLeaveResponse.StatusCode);

var rejectedLeave = await rejectedLeaveResponse.Content
    .ReadFromJsonAsync<LeaveResponse>();

Assert.NotNull(rejectedLeave);
Assert.Equal(LeaveStatus.Pending, rejectedLeave.Status);

// Admin talebi reddeder.
client.DefaultRequestHeaders.Authorization =
    new AuthenticationHeaderValue(
        "Bearer", adminLogin.AccessToken);

var rejectResponse = await client.PostAsync(
    $"/admin/leaves/{rejectedLeave.Id}/reject",
    null);

Assert.Equal(HttpStatusCode.OK, rejectResponse.StatusCode);

// Çalışan bakiyesini tekrar kontrol eder.
client.DefaultRequestHeaders.Authorization =
    new AuthenticationHeaderValue(
        "Bearer", employeeAccessToken);

var balanceAfterRejectionResponse = await client.GetAsync("/me");

Assert.Equal(
    HttpStatusCode.OK,
    balanceAfterRejectionResponse.StatusCode);

var balanceAfterRejection = await balanceAfterRejectionResponse.Content
    .ReadFromJsonAsync<System.Text.Json.JsonElement>();

Assert.Equal(
    19,
    balanceAfterRejection.GetProperty("vacationBalance").GetInt32());

    // Üçüncü izin talebi: Çalışan kendi bekleyen talebini iptal eder.
var cancelLeaveResponse = await client.PostAsJsonAsync(
    "/me/leaves",
    new CreateLeaveRequest
    {
        StartDate = new DateOnly(2026, 7, 8),
        EndDate = new DateOnly(2026, 7, 8),
        Type = LeaveType.Vacation,
        Reason = "Cancel leave test"
    });

Assert.Equal(
    HttpStatusCode.Created,
    cancelLeaveResponse.StatusCode);

var cancelLeave = await cancelLeaveResponse.Content
    .ReadFromJsonAsync<LeaveResponse>();

Assert.NotNull(cancelLeave);
Assert.Equal(LeaveStatus.Pending, cancelLeave.Status);

var cancelResponse = await client.DeleteAsync(
    $"/me/leaves/{cancelLeave.Id}");

Assert.Equal(HttpStatusCode.OK, cancelResponse.StatusCode);

// Dördüncü senaryo: Onaylanmış izinle çakışan talep reddedilir.
var overlapResponse = await client.PostAsJsonAsync(
    "/me/leaves",
    new CreateLeaveRequest
    {
        StartDate = new DateOnly(2026, 7, 6),
        EndDate = new DateOnly(2026, 7, 6),
        Type = LeaveType.Vacation,
        Reason = "Overlap test"
    });

Assert.Equal(
    HttpStatusCode.Conflict,
    overlapResponse.StatusCode);

    // Beşinci senaryo: Bakiyeyi aşan izin onaylanamamalı.
client.DefaultRequestHeaders.Authorization =
    new AuthenticationHeaderValue(
        "Bearer", employeeAccessToken);

var excessiveLeaveResponse = await client.PostAsJsonAsync(
    "/me/leaves",
    new CreateLeaveRequest
    {
        StartDate = new DateOnly(2026, 7, 7),
        EndDate = new DateOnly(2026, 8, 4),
        Type = LeaveType.Vacation,
        Reason = "Exceeds balance test"
    });

Assert.Equal(
    HttpStatusCode.Created,
    excessiveLeaveResponse.StatusCode);

var excessiveLeave = await excessiveLeaveResponse.Content
    .ReadFromJsonAsync<LeaveResponse>();

Assert.NotNull(excessiveLeave);
Assert.Equal(LeaveStatus.Pending, excessiveLeave.Status);

// Admin izin talebini onaylamayı dener.
client.DefaultRequestHeaders.Authorization =
    new AuthenticationHeaderValue(
        "Bearer", adminLogin.AccessToken);

var excessiveApproveResponse = await client.PostAsync(
    $"/admin/leaves/{excessiveLeave.Id}/approve",
    null);

Assert.Equal(
    HttpStatusCode.Conflict,
    excessiveApproveResponse.StatusCode);

var errorJson = await excessiveApproveResponse.Content
    .ReadFromJsonAsync<System.Text.Json.JsonElement>();

Assert.Equal(
    "leave.exceeds-balance",
    errorJson.GetProperty("code").GetString());

// Çalışan bakiyesinin değişmediğini kontrol et.
client.DefaultRequestHeaders.Authorization =
    new AuthenticationHeaderValue(
        "Bearer", employeeAccessToken);

var balanceAfterExcessiveLeaveResponse =
    await client.GetAsync("/me");

var balanceAfterExcessiveLeave =
    await balanceAfterExcessiveLeaveResponse.Content
        .ReadFromJsonAsync<System.Text.Json.JsonElement>();

Assert.Equal(
    19,
    balanceAfterExcessiveLeave
        .GetProperty("vacationBalance").GetInt32());

        using (var scope = _factory.CreateDbContextScope())
        {
            var db = scope.ServiceProvider
                .GetRequiredService<AttendanceDbContext>();

            var excessiveLeaveFromDb = await db.LeaveRequests
    .SingleAsync(r => r.Id == excessiveLeave.Id);

Assert.Equal(
    LeaveStatus.Pending,
    excessiveLeaveFromDb.Status);

            var balance = await db.LeaveYearBalances
                .SingleAsync(b => b.EmployeeId == leave.EmployeeId);

            var approvedLeave = await db.LeaveRequests
                .SingleAsync(r => r.Id == leave.Id);

            var cancelledLeave = await db.LeaveRequests
                .SingleAsync(r => r.Id == cancelLeave.Id);

            Assert.Equal(LeaveStatus.Cancelled, cancelledLeave.Status);

            var rejectedLeaveFromDb = await db.LeaveRequests
                .SingleAsync(r => r.Id == rejectedLeave.Id);

            Assert.Equal(LeaveStatus.Rejected, rejectedLeaveFromDb.Status);

            Assert.Equal(LeaveStatus.Approved, approvedLeave.Status);
            Assert.Equal(LeaveType.Vacation, approvedLeave.Type);
            Assert.Equal(new DateOnly(2026, 7, 6), approvedLeave.StartDate);
            Assert.Equal(new DateOnly(2026, 7, 6), approvedLeave.EndDate);
            Assert.Equal(20, balance.Entitlement);
            Assert.Equal(0, balance.CarriedIn);
            Assert.Equal(0, balance.ManualAdjustment);
        }
    }
}
