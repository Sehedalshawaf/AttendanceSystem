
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
}
