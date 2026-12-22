using System.Net;
using Microsoft.AspNetCore.Mvc.Testing;
using Xunit;

namespace CatalogService.Api.Tests;

public sealed class HealthCheckTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly WebApplicationFactory<Program> _factory;

    public HealthCheckTests(WebApplicationFactory<Program> factory)
    {
        _factory = factory.WithWebHostBuilder(host => host.UseSetting(
            "ConnectionStrings:Default",
            Environment.GetEnvironmentVariable("ConnectionStrings__Default") ?? "Server=localhost;Database=not-configured"));
    }

    [Fact]
    public async Task HealthEndpoint_ReturnsOk()
    {
        var client = _factory.CreateClient();
        var response = await client.GetAsync("/health");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }
}
