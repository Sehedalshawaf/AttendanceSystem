using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Time.Testing;
using Attendance.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Xunit;

using Testcontainers.MsSql;

using Microsoft.AspNetCore.Mvc.Testing;

namespace Attendance.Tests.Integration.Infrastructure;

public class AttendanceApiFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    private readonly MsSqlContainer _sqlContainer =
        new MsSqlBuilder("mcr.microsoft.com/mssql/server:2022-latest")
            .Build();
    public FakeTimeProvider FakeTimeProvider { get; } =
       new(new DateTimeOffset(2026, 7, 1, 12, 0, 0, TimeSpan.Zero));
    public HttpClient CreateTestClient()
{
    return CreateClient();
}

public IServiceScope CreateDbContextScope()
{
    return Services.CreateScope();
}

    
protected override void ConfigureWebHost(
    Microsoft.AspNetCore.Hosting.IWebHostBuilder builder)
{
    // JWT test ayarları
    builder.ConfigureAppConfiguration((context, config) =>
    {
        config.AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["Jwt:Key"] = "AttendanceSystemIntegrationTestKeyOnly2026SecureLength123456",
            ["Jwt:Issuer"] = "AttendanceSystem",
            ["Jwt:Audience"] = "AttendanceSystem",
            ["Jwt:AccessTokenMinutes"] = "60"
        });
    });

    // Mevcut veritabanı ve zaman ayarları
    builder.ConfigureServices(services =>
    {
        services.RemoveAll<DbContextOptions<AttendanceDbContext>>();
        services.RemoveAll<TimeProvider>();
        services.AddSingleton<TimeProvider>(FakeTimeProvider);

        services.AddDbContext<AttendanceDbContext>(options =>
            options.UseSqlServer(_sqlContainer.GetConnectionString()));
    });
}

    
public async Task InitializeAsync()
{
    await _sqlContainer.StartAsync();

    using var scope = Services.CreateScope();
    var dbContext = scope.ServiceProvider
        .GetRequiredService<AttendanceDbContext>();

    await dbContext.Database.MigrateAsync();
}


    public new async Task DisposeAsync()
    {
    await base.DisposeAsync();
    await _sqlContainer.DisposeAsync();
    }
}

