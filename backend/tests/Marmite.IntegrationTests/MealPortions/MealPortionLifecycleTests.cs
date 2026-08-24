using System.Net;
using System.Net.Http.Json;

namespace Marmite.IntegrationTests.MealPortions;

public sealed class MealPortionLifecycleTests : IClassFixture<MarmiteApiFactory>
{
    private readonly MarmiteApiFactory _factory;

    public MealPortionLifecycleTests(MarmiteApiFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task Create_should_create_meal_portion()
    {
        var client = _factory.CreateClient();

        var mealOfferId = await CreateMealOffer(client);

        var response = await client.PostAsJsonAsync(
            "/api/meals/portions",
            new
            {
                MealOfferId = mealOfferId
            });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);

        var created =
            await response.Content
                .ReadFromJsonAsync<MealPortionActionResponse>();

        Assert.NotNull(created);
        Assert.True(created!.Success);
    }

    [Fact]
    public async Task Reserve_should_reserve_meal_portion()
    {
        var client = _factory.CreateClient();

        var mealOfferId = await CreateMealOffer(client);

        var createResponse = await client.PostAsJsonAsync(
            "/api/meals/portions",
            new
            {
                MealOfferId = mealOfferId
            });

        Assert.Equal(HttpStatusCode.Created, createResponse.StatusCode);

        var created =
            await createResponse.Content
                .ReadFromJsonAsync<CreateMealPortionResponse>();

        Assert.NotNull(created);

        var reserveResponse = await client.PostAsync(
            $"/api/meals/portions/{created!.MealPortionId}/reserve",
            null);

        var errorBody = await reserveResponse.Content.ReadAsStringAsync();

        Console.WriteLine(errorBody);

        Assert.Equal(HttpStatusCode.OK, reserveResponse.StatusCode);
    }

    [Fact]
    public async Task Reserve_should_reject_unknown_meal_portion()
    {
        var client = _factory.CreateClient();

        var response = await client.PostAsync(
            $"/api/meals/portions/{Guid.NewGuid()}/reserve",
            null);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    private static async Task<Guid> CreateMealOffer(
        HttpClient client)
    {
        var response = await client.PostAsJsonAsync(
            "/api/meals",
        new
        {
            CookId = Guid.Parse(
        "22222222-2222-2222-2222-222222222222"),
            Type = 1,
            AvailableQuantity = 5,
            Containers = new[] { 1 }
        });


        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var created =
            await response.Content
                .ReadFromJsonAsync<CreateMealOfferResponse>();

        Assert.NotNull(created);

        return created!.MealOfferId;
    }

    private sealed record CreateMealOfferResponse(
        bool Success,
        Guid MealOfferId);

    private sealed record CreateMealPortionResponse(
        bool Success,
        Guid MealPortionId);

    private sealed record MealPortionActionResponse(
        bool Success);
}
