using System.Net;
using System.Net.Http.Json;
using Marmite.Contracts.Orders;

namespace Marmite.IntegrationTests;

public sealed class OrderCreationTests : IClassFixture<MarmiteApiFactory>
{
    private readonly MarmiteApiFactory _factory;

    public OrderCreationTests(MarmiteApiFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task Create_should_return_created_order_with_pickup_code()
    {
        var client = _factory.CreateClient();

        var response = await client.PostAsJsonAsync(
            "/api/orders",
            new CreateOrderRequest(
                Guid.Parse("33333333-3333-3333-3333-333333333333"),
                2));

        Assert.Equal(
            HttpStatusCode.Created,
            response.StatusCode);

        var created =
            await response.Content
                .ReadFromJsonAsync<CreateOrderResponse>();

        Assert.NotNull(created);
        Assert.NotNull(created!.PickupCode);
        Assert.Equal(6, created.PickupCode.Length);
    }
}
