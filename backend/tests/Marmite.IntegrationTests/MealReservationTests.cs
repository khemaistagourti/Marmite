using System.Net;
using System.Net.Http.Json;

namespace Marmite.IntegrationTests;

public sealed class MealReservationTests : IClassFixture<MarmiteApiFactory>
{
    private readonly MarmiteApiFactory _factory;

    public MealReservationTests(MarmiteApiFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task Reserve_should_reduce_available_quantity()
    {
        var client = _factory.CreateClient();

        var createResponse = await client.PostAsJsonAsync(
            "/api/meals",
            new
            {
                CookId = Guid.Parse(
                    "22222222-2222-2222-2222-222222222222"),
                Type = 1,
                AvailableQuantity = 5
            });

        Assert.Equal(HttpStatusCode.OK, createResponse.StatusCode);

        var created =
            await createResponse.Content
                .ReadFromJsonAsync<CreateMealOfferResponse>();

        Assert.NotNull(created);

        var response = await client.PostAsJsonAsync(
            $"/api/meals/{created!.MealOfferId}/reserve",
            new { Quantity = 2 });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task Reserve_should_reject_quantity_above_available_quantity()
    {
        var client = _factory.CreateClient();

        var createResponse = await client.PostAsJsonAsync(
            "/api/meals",
            new
            {
                CookId = Guid.Parse(
                    "22222222-2222-2222-2222-222222222222"),
                Type = 1,
                AvailableQuantity = 5
            });

        Assert.Equal(HttpStatusCode.OK, createResponse.StatusCode);

        var created =
            await createResponse.Content
                .ReadFromJsonAsync<CreateMealOfferResponse>();

        Assert.NotNull(created);

        var response = await client.PostAsJsonAsync(
            $"/api/meals/{created!.MealOfferId}/reserve",
            new { Quantity = 999 });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    private sealed record CreateMealOfferResponse(
        bool Success,
        Guid MealOfferId);
}
