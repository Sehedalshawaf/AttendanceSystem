
using Attendance.Domain.Entities;
using Attendance.Domain.Enums;
using Attendance.Infrastructure.Persistence;
using Attendance.Tests.Integration.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Attendance.Tests.Integration;

public class IdentityPersistenceTests : IClassFixture<AttendanceApiFactory>
{
    private readonly AttendanceApiFactory _factory;

    public IdentityPersistenceTests(AttendanceApiFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task UserAndEmployee_CanBeSavedAndRead()
    {
        var now = DateTime.UtcNow;

        var user = new User
        {
            Email = $"employee-{Guid.NewGuid():N}@example.com",
            PasswordHash = "test-password-hash",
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

        using (var scope = _factory.CreateDbContextScope())
        {
            var db = scope.ServiceProvider
                .GetRequiredService<AttendanceDbContext>();

            db.Employees.Add(employee);
            await db.SaveChangesAsync();
        }

        using (var scope = _factory.CreateDbContextScope())
        {
            var db = scope.ServiceProvider
                .GetRequiredService<AttendanceDbContext>();

            var savedEmployee = await db.Employees
                .Include(e => e.User)
                .SingleAsync(e => e.Code == employee.Code);

            Assert.Equal(employee.Code, savedEmployee.Code);
            Assert.Equal(user.Email, savedEmployee.User.Email);
            Assert.Equal(user.Id, savedEmployee.UserId);
        }
    }
}
