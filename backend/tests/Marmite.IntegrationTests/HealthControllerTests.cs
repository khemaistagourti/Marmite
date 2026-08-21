using System.Net;

namespace Marmite.IntegrationTests;

public sealed class HealthControllerTests : IClassFixture<MarmiteApiFactory>
{
    private readonly MarmiteApiFactory _factory;

    public HealthControllerTests(MarmiteApiFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task Get_should_return_healthy_status()
    {
        var client = _factory.CreateClient();

        var response = await client.GetAsync("/api/health");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var content = await response.Content.ReadAsStringAsync();

        Assert.Contains("\"status\":\"Healthy\"", content);
    }
}
