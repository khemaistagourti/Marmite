using System.Net;
using System.Net.Http.Json;
using Marmite.Contracts.Orders;

namespace Marmite.IntegrationTests;

public sealed class OrderAllocationTests : IClassFixture<MarmiteApiFactory>
{
    private readonly MarmiteApiFactory _factory;

    public OrderAllocationTests(MarmiteApiFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task Allocate_should_succeed_for_existing_order()
    {
        var client = _factory.CreateClient();

        var createResponse = await client.PostAsJsonAsync(
            "/api/orders",
            new CreateOrderRequest(
                Guid.Parse("33333333-3333-3333-3333-333333333333"),
                5));

        Assert.Equal(
            HttpStatusCode.Created,
            createResponse.StatusCode);

        var created =
            await createResponse.Content
                .ReadFromJsonAsync<CreateOrderResponse>();

        Assert.NotNull(created);

        var response = await client.PostAsJsonAsync(
            $"/api/orders/{created!.PickupCode}/allocate",
            new AllocateOrderLineRequest(2));

        Assert.Equal(
            HttpStatusCode.OK,
            response.StatusCode);
    }

    [Fact]
    public async Task Allocate_should_reject_quantity_above_order_quantity()
    {
        var client = _factory.CreateClient();

        var createResponse = await client.PostAsJsonAsync(
            "/api/orders",
            new CreateOrderRequest(
                Guid.Parse("33333333-3333-3333-3333-333333333333"),
                2));

        Assert.Equal(
            HttpStatusCode.Created,
            createResponse.StatusCode);

        var created =
            await createResponse.Content
                .ReadFromJsonAsync<CreateOrderResponse>();

        Assert.NotNull(created);

        var response = await client.PostAsJsonAsync(
            $"/api/orders/{created!.PickupCode}/allocate",
            new AllocateOrderLineRequest(5));

        Assert.Equal(
            HttpStatusCode.BadRequest,
            response.StatusCode);
    }
}
