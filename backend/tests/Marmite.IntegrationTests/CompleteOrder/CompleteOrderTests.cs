using Marmite.Persistence.Database;
using Microsoft.Extensions.DependencyInjection;
using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
namespace Marmite.IntegrationTests.CompleteOrder;

public sealed class CompleteOrderTests : IClassFixture<MarmiteApiFactory>
{
    private readonly MarmiteApiFactory _factory;

    public CompleteOrderTests(MarmiteApiFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task Complete_should_complete_ready_order_with_valid_pickup_code()
    {
        var client = _factory.CreateClient();

        // First, create a meal offer with required safety-critical containers
        var mealCreateResponse = await client.PostAsJsonAsync(
            "/api/meals",
            new
            {
                CookId = Guid.Parse("22222222-2222-2222-2222-222222222222"),
                Type = 1, // MainDish
                AvailableQuantity = 5,
                Price = 10m,
                Containers = new[] { 1 } // SafetyCritical container
            });

        Assert.Equal(HttpStatusCode.OK, mealCreateResponse.StatusCode);

        var mealOfferResponse = await mealCreateResponse.Content
            .ReadFromJsonAsync<CreateMealOfferResponse>();

        Assert.NotNull(mealOfferResponse);
        Assert.NotEqual(Guid.Empty, mealOfferResponse!.MealOfferId);

        var createResponse = await client.PostAsJsonAsync(
            "/api/orders",
            new
            {
                MealId = mealOfferResponse.MealOfferId,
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
        using (var scope = _factory.Services.CreateScope())
        {
            var dbContext = scope.ServiceProvider
                .GetRequiredService<MarmiteDbContext>();

            var order = await dbContext.Orders
                .SingleAsync(x => x.PickupCode == created.PickupCode);

            Assert.True(order.ValidatePayment().IsSuccess);

            await dbContext.SaveChangesAsync();
        }
        var completeResponse = await client.PostAsync(
            $"/api/orders/{created.PickupCode}/complete",
            null);

        Assert.Equal(
            HttpStatusCode.OK,
            completeResponse.StatusCode);
    }

    [Fact]
    public async Task Complete_should_reject_order_that_is_not_ready_for_pickup()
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

        var completeResponse = await client.PostAsync(
            $"/api/orders/{created!.PickupCode}/complete",
            null);

        Assert.Equal(
            HttpStatusCode.BadRequest,
            completeResponse.StatusCode);
    }

    private sealed record CreateOrderResponse(
        string PickupCode);

    private sealed record CreateMealOfferResponse(
        Guid MealOfferId);
}
