using System.Text.Json;

using System.Net;
using Attendance.Tests.Integration.Infrastructure;
using Xunit;

namespace Attendance.Tests.Integration;

public class HealthEndpointTests : IClassFixture<AttendanceApiFactory>
{
    private readonly AttendanceApiFactory _factory;

    public HealthEndpointTests(AttendanceApiFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task HealthEndpoint_Returns200OK()
    {
        using var client = _factory.CreateClient();

        var response = await client.GetAsync("/health");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task SwaggerUiAndDocument_ExposeGroupedEndpointsAndCorrectAuthRequirements()
    {
        using var client = _factory.CreateClient();

        var uiResponse = await client.GetAsync("/swagger/index.html");
        Assert.Equal(HttpStatusCode.OK, uiResponse.StatusCode);

        var documentResponse = await client.GetAsync("/swagger/v1/swagger.json");
        Assert.Equal(HttpStatusCode.OK, documentResponse.StatusCode);

        using var document = JsonDocument.Parse(
            await documentResponse.Content.ReadAsStringAsync());

        var root = document.RootElement;
        var paths = root.GetProperty("paths");
        var tags = paths.EnumerateObject()
            .SelectMany(path => path.Value.EnumerateObject())
            .Where(operation => operation.Value.TryGetProperty("tags", out _))
            .SelectMany(operation => operation.Value.GetProperty("tags").EnumerateArray())
            .Select(tag => tag.GetString())
            .Where(tag => tag != null)
            .ToHashSet();

        Assert.Contains("Auth", tags);
        Assert.Contains("Employees", tags);
        Assert.Contains("Config", tags);
        Assert.Contains("Attendance", tags);
        Assert.Contains("Leave", tags);
        Assert.Contains("Reports", tags);

        Assert.True(
            root.GetProperty("components")
                .GetProperty("securitySchemes")
                .TryGetProperty("Bearer", out _));

        var loginOperation = paths.GetProperty("/auth/login")
            .GetProperty("post");
        Assert.False(loginOperation.TryGetProperty("security", out _));

        var employeesOperation = paths.GetProperty("/admin/employees")
            .GetProperty("get");
        Assert.True(employeesOperation.TryGetProperty("security", out _));

        var leaveBalanceAdjustment = paths
            .GetProperty("/admin/employees/{id}/leave-balance/adjust")
            .GetProperty("post");
        Assert.Contains(
            "Leave",
            leaveBalanceAdjustment.GetProperty("tags")
                .EnumerateArray()
                .Select(tag => tag.GetString()));

        var scheduleOperation = paths.GetProperty("/admin/work-schedule")
            .GetProperty("post");
        Assert.True(
            scheduleOperation.GetProperty("requestBody")
                .GetProperty("content")
                .GetProperty("application/json")
                .TryGetProperty("example", out _));
    }

}
