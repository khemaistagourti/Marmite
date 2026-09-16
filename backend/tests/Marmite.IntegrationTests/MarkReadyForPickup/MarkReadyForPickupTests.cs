using System.Net;
using System.Net.Http.Json;

namespace Marmite.IntegrationTests.MarkReadyForPickup;

public sealed class MarkReadyForPickupTests : IClassFixture<MarmiteApiFactory>
{
    private readonly MarmiteApiFactory _factory;

    public MarkReadyForPickupTests(MarmiteApiFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task Ready_should_mark_fully_allocated_order_ready_for_pickup()
    {
        var client = _factory.CreateClient();

        var createResponse = await client.PostAsJsonAsync(
            "/api/orders",
            new
            {
                MealId = Guid.Parse(
                    "11111111-1111-1111-1111-111111111111"),
                Quantity = 2
            });

        Assert.Equal(
            HttpStatusCode.Created,
            createResponse.StatusCode);

        var created =
            await createResponse.Content
                .ReadFromJsonAsync<CreateOrderResponse>();

        Assert.NotNull(created);

        var allocateResponse = await client.PostAsJsonAsync(
            $"/api/orders/{created!.PickupCode}/allocate",
            new { Quantity = 2 });

        Assert.Equal(
            HttpStatusCode.OK,
            allocateResponse.StatusCode);

        var confirmResponse = await client.PostAsync(
            $"/api/orders/{created.PickupCode}/confirm",
            null);

        Assert.Equal(
            HttpStatusCode.OK,
            confirmResponse.StatusCode);

        var readyResponse = await client.PostAsync(
            $"/api/orders/{created.PickupCode}/ready",
            null);

        Assert.Equal(
            HttpStatusCode.OK,
            readyResponse.StatusCode);
    }

    [Fact]
    public async Task Ready_should_reject_pending_order()
    {
        var client = _factory.CreateClient();

        var createResponse = await client.PostAsJsonAsync(
            "/api/orders",
            new
            {
                MealId = Guid.Parse(
                    "11111111-1111-1111-1111-111111111111"),
                Quantity = 2
            });

        Assert.Equal(
            HttpStatusCode.Created,
            createResponse.StatusCode);

        var created =
            await createResponse.Content
                .ReadFromJsonAsync<CreateOrderResponse>();

        Assert.NotNull(created);

        var readyResponse = await client.PostAsync(
            $"/api/orders/{created!.PickupCode}/ready",
            null);

        Assert.Equal(
            HttpStatusCode.BadRequest,
            readyResponse.StatusCode);
    }

    private sealed record CreateOrderResponse(
        string PickupCode);
}
