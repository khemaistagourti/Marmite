using System.Net;
using System.Net.Http.Json;

namespace Marmite.IntegrationTests;

public sealed class OrderConfirmationTests : IClassFixture<MarmiteApiFactory>
{
    private readonly MarmiteApiFactory _factory;

    public OrderConfirmationTests(MarmiteApiFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task Confirm_should_confirm_fully_allocated_order()
    {
        var client = _factory.CreateClient();

        var createResponse = await client.PostAsJsonAsync(
            "/api/orders",
            new
            {
                MealId = Guid.NewGuid(),
                Quantity = 5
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
            new { Quantity = 5 });

        Assert.Equal(
            HttpStatusCode.OK,
            allocateResponse.StatusCode);

        var confirmResponse = await client.PostAsync(
            $"/api/orders/{created.PickupCode}/confirm",
            null);

        Assert.Equal(
            HttpStatusCode.OK,
            confirmResponse.StatusCode);
    }

    [Fact]
    public async Task Confirm_should_reject_partially_allocated_order()
    {
        var client = _factory.CreateClient();

        var createResponse = await client.PostAsJsonAsync(
            "/api/orders",
            new
            {
                MealId = Guid.NewGuid(),
                Quantity = 5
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
            HttpStatusCode.BadRequest,
            confirmResponse.StatusCode);
    }

    private sealed record CreateOrderResponse(
        string PickupCode);
}
