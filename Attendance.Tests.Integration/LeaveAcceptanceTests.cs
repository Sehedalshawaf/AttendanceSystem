using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Attendance.Application.DTOs;
using Attendance.Application.Interfaces;
using Attendance.Application.Leaves;
using Attendance.Domain.Entities;
using Attendance.Domain.Enums;
using Attendance.Infrastructure.Persistence;
using Attendance.Tests.Integration.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

public class LeaveAcceptanceTests : IClassFixture<AttendanceApiFactory>
{
    private readonly AttendanceApiFactory _factory;

    public LeaveAcceptanceTests(AttendanceApiFactory factory) => _factory = factory;

    [Fact]
    public async Task CarryOver_FirstReadOfNextYear_CarriesClosingBalance()
    {
        var setup = await CreateSetupAsync();
        using var client = setup.Client;
        client.DefaultRequestHeaders.Authorization = new("Bearer", setup.EmployeeToken);

        var create = await client.PostAsJsonAsync("/me/leaves", new CreateLeaveRequest
        {
            StartDate = new DateOnly(2026, 7, 6),
            EndDate = new DateOnly(2026, 7, 10),
            Type = LeaveType.Vacation,
            Reason = "Five workday carry-over test"
        });
        Assert.Equal(HttpStatusCode.Created, create.StatusCode);
        var leave = await create.Content.ReadFromJsonAsync<LeaveResponse>();
        Assert.NotNull(leave);

        client.DefaultRequestHeaders.Authorization = new("Bearer", setup.AdminToken);
        var approve = await client.PostAsync($"/admin/leaves/{leave.Id}/approve", null);
        Assert.Equal(HttpStatusCode.OK, approve.StatusCode);

        _factory.FakeTimeProvider.SetUtcNow(
            new DateTimeOffset(2027, 1, 1, 12, 0, 0, TimeSpan.Zero));

        client.DefaultRequestHeaders.Authorization = new("Bearer", setup.EmployeeToken);
        var meResponse = await client.GetAsync("/me");
        Assert.Equal(HttpStatusCode.OK, meResponse.StatusCode);
        var me = await meResponse.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(35, me.GetProperty("vacationBalance").GetInt32());

        using var scope = _factory.CreateDbContextScope();
        var db = scope.ServiceProvider.GetRequiredService<AttendanceDbContext>();
        var row = await db.LeaveYearBalances.SingleAsync(
            b => b.EmployeeId == leave.EmployeeId && b.Year == 2027);
        Assert.Equal(20, row.Entitlement);
        Assert.Equal(15, row.CarriedIn);
        Assert.Equal(0, row.ManualAdjustment);
    }

    [Fact]
    public async Task AdjustLeaveBalance_UpdatesBalanceAndWritesAudit()
    {
        var setup = await CreateSetupAsync();
        using var client = setup.Client;
        client.DefaultRequestHeaders.Authorization = new("Bearer", setup.AdminToken);

        var response = await client.PostAsJsonAsync(
            $"/admin/employees/{setup.EmployeeId}/leave-balance/adjust",
            new AdjustLeaveBalanceRequest
            {
                Year = 2026,
                Delta = -3,
                Reason = "Integration test manual adjustment"
            });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(17, body.GetProperty("balance").GetInt32());

        client.DefaultRequestHeaders.Authorization = new("Bearer", setup.EmployeeToken);
        var meResponse = await client.GetAsync("/me");
        Assert.Equal(HttpStatusCode.OK, meResponse.StatusCode);
        var me = await meResponse.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(17, me.GetProperty("vacationBalance").GetInt32());

        using var scope = _factory.CreateDbContextScope();
        var db = scope.ServiceProvider.GetRequiredService<AttendanceDbContext>();
        var audit = await db.LeaveBalanceAudits.SingleAsync(
            a => a.EmployeeId == setup.EmployeeId && a.Year == 2026);
        Assert.Equal(0, audit.DeltaBefore);
        Assert.Equal(-3, audit.DeltaAfter);
        Assert.Equal(setup.AdminUserId, audit.ChangedByUserId);
        Assert.Equal("Integration test manual adjustment", audit.Reason);

        var row = await db.LeaveYearBalances.SingleAsync(
            b => b.EmployeeId == setup.EmployeeId && b.Year == 2026);
        Assert.Equal(-3, row.ManualAdjustment);
    }

    [Fact]
    public async Task Employee_CannotCancelAnotherEmployeesPendingLeave()
    {
        var setup = await CreateSetupAsync();
        using var client = setup.Client;
        client.DefaultRequestHeaders.Authorization = new("Bearer", setup.EmployeeToken);

        var create = await client.PostAsJsonAsync("/me/leaves", new CreateLeaveRequest
        {
            StartDate = new DateOnly(2026, 7, 6),
            EndDate = new DateOnly(2026, 7, 6),
            Type = LeaveType.Vacation,
            Reason = "Other employee cancellation test"
        });
        Assert.Equal(HttpStatusCode.Created, create.StatusCode);
        var leave = await create.Content.ReadFromJsonAsync<LeaveResponse>();
        Assert.NotNull(leave);

        client.DefaultRequestHeaders.Authorization = new("Bearer", setup.AdminToken);
        var secondEmail = $"second-{Guid.NewGuid():N}@example.com";
        const string secondPassword = "EmployeePassword123!";
        var now = _factory.FakeTimeProvider.GetUtcNow().UtcDateTime;
        var createSecond = await client.PostAsJsonAsync("/admin/employees", new CreateEmployeeRequest
        {
            FirstName = "Second",
            LastName = "Employee",
            Email = secondEmail,
            Password = secondPassword,
            RequiredHoursPerDay = 8m,
            AnnualVacationDays = 20,
            HireDate = now
        });
        Assert.Equal(HttpStatusCode.OK, createSecond.StatusCode);

        client.DefaultRequestHeaders.Authorization = null;
        var login = await client.PostAsJsonAsync("/auth/login", new LoginRequest
        {
            Email = secondEmail,
            Password = secondPassword
        });
        Assert.Equal(HttpStatusCode.OK, login.StatusCode);
        var secondLogin = await login.Content.ReadFromJsonAsync<LoginResponse>();
        Assert.NotNull(secondLogin);

        client.DefaultRequestHeaders.Authorization =
            new("Bearer", secondLogin.AccessToken);
        var cancel = await client.DeleteAsync($"/me/leaves/{leave.Id}");
        Assert.Equal(HttpStatusCode.NotFound, cancel.StatusCode);

        using var scope = _factory.CreateDbContextScope();
        var db = scope.ServiceProvider.GetRequiredService<AttendanceDbContext>();
        var persisted = await db.LeaveRequests.SingleAsync(r => r.Id == leave.Id);
        Assert.Equal(LeaveStatus.Pending, persisted.Status);
        Assert.Equal(setup.EmployeeId, persisted.EmployeeId);
    }

    private async Task<TestSetup> CreateSetupAsync()
    {
        _factory.FakeTimeProvider.SetUtcNow(
            new DateTimeOffset(2026, 7, 1, 12, 0, 0, TimeSpan.Zero));
        var now = _factory.FakeTimeProvider.GetUtcNow().UtcDateTime;
        var adminEmail = $"admin-{Guid.NewGuid():N}@example.com";
        const string adminPassword = "AdminPassword123!";
        var employeeEmail = $"employee-{Guid.NewGuid():N}@example.com";
        const string employeePassword = "EmployeePassword123!";

        using (var scope = _factory.CreateDbContextScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AttendanceDbContext>();
            var hasher = scope.ServiceProvider.GetRequiredService<IPasswordHasher>();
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

            if (!await db.WorkDayScheduleVersions.AnyAsync())
            {
                db.WorkDayScheduleVersions.Add(new WorkDayScheduleVersion
                {
                    EffectiveFrom = new DateOnly(2026, 1, 1),
                    CreatedByUserId = admin.Id,
                    CreatedAtUtc = now,
                    Days = Enumerable.Range(0, 7).Select(day => new WorkDayScheduleDay
                    {
                        DayOfWeek = (byte)day,
                        IsWorkDay = day >= 1 && day <= 5
                    }).ToList()
                });
                await db.SaveChangesAsync();
            }
        }

        var client = _factory.CreateTestClient();
        var adminResponse = await client.PostAsJsonAsync("/auth/login",
            new LoginRequest { Email = adminEmail, Password = adminPassword });
        Assert.Equal(HttpStatusCode.OK, adminResponse.StatusCode);
        var adminLogin = await adminResponse.Content.ReadFromJsonAsync<LoginResponse>();
        Assert.NotNull(adminLogin);

        client.DefaultRequestHeaders.Authorization = new("Bearer", adminLogin.AccessToken);
        var employeeResponse = await client.PostAsJsonAsync("/admin/employees",
            new CreateEmployeeRequest
            {
                FirstName = "Leave",
                LastName = "Acceptance",
                Email = employeeEmail,
                Password = employeePassword,
                RequiredHoursPerDay = 8m,
                AnnualVacationDays = 20,
                HireDate = now
            });
        Assert.Equal(HttpStatusCode.OK, employeeResponse.StatusCode);
        var employeeJson = await employeeResponse.Content.ReadFromJsonAsync<JsonElement>();
        var employeeId = employeeJson.GetProperty("id").GetInt32();

        client.DefaultRequestHeaders.Authorization = null;
        var employeeLoginResponse = await client.PostAsJsonAsync("/auth/login",
            new LoginRequest { Email = employeeEmail, Password = employeePassword });
        Assert.Equal(HttpStatusCode.OK, employeeLoginResponse.StatusCode);
        var employeeLogin = await employeeLoginResponse.Content.ReadFromJsonAsync<LoginResponse>();
        Assert.NotNull(employeeLogin);

        using var idScope = _factory.CreateDbContextScope();
        var idDb = idScope.ServiceProvider.GetRequiredService<AttendanceDbContext>();
        var adminId = await idDb.Users.Where(u => u.Email == adminEmail)
            .Select(u => u.Id).SingleAsync();

        return new TestSetup(client, adminLogin.AccessToken, employeeLogin.AccessToken,
            employeeId, adminId);
    }

    private sealed record TestSetup(
        HttpClient Client,
        string AdminToken,
        string EmployeeToken,
        int EmployeeId,
        int AdminUserId);
}
