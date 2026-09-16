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

        var cook = await CreateCook(client);

        await ActivateCook(client, cook.CookId);

        var mealOfferId = await CreateMealOffer(client, cook.CookId);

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

        var cook = await CreateCook(client);

        await ActivateCook(client, cook.CookId);

        var mealOfferId = await CreateMealOffer(client, cook.CookId);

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

        Assert.Equal(HttpStatusCode.OK, reserveResponse.StatusCode);
    }

    [Fact]
    public async Task Reserve_should_reject_when_cook_is_suspended()
    {
        var client = _factory.CreateClient();

        var cook = await CreateCook(client);

        await ActivateCook(client, cook.CookId);

        var mealOfferId = await CreateMealOffer(client, cook.CookId);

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

        var suspendResponse = await client.PostAsync(
            $"/api/cooks/{cook.CookId}/suspend",
            null);

        Assert.Equal(HttpStatusCode.OK, suspendResponse.StatusCode);

        var reserveResponse = await client.PostAsync(
            $"/api/meals/portions/{created!.MealPortionId}/reserve",
            null);

        Assert.Equal(HttpStatusCode.BadRequest, reserveResponse.StatusCode);

        var error =
            await reserveResponse.Content
                .ReadFromJsonAsync<ErrorResponse>();

        Assert.NotNull(error);
        Assert.Equal("MealOffer.SuspendedCook", error!.Code);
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
        HttpClient client,
        Guid cookId)
    {
        var response = await client.PostAsJsonAsync(
            "/api/meals",
            new
            {
                CookId = cookId,
                Type = 1,
                AvailableQuantity = 5,
                Price = 10m,
                Containers = new[] { 1 }
            });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var created =
            await response.Content
                .ReadFromJsonAsync<CreateMealOfferResponse>();

        Assert.NotNull(created);

        return created!.MealOfferId;
    }

    private static async Task<CreateCookResponse> CreateCook(
        HttpClient client)
    {
        var response = await client.PostAsync(
            "/api/cooks",
            content: null);

        Assert.Equal(
            HttpStatusCode.OK,
            response.StatusCode);

        var created =
            await response.Content
                .ReadFromJsonAsync<CreateCookResponse>();

        Assert.NotNull(created);

        return created!;
    }

    private static async Task ActivateCook(
        HttpClient client,
        Guid cookId)
    {
        var response = await client.PostAsync(
            $"/api/cooks/{cookId}/activate",
            content: null);

        Assert.Equal(
            HttpStatusCode.OK,
            response.StatusCode);
    }

    private sealed record CreateCookResponse(
        bool Success,
        Guid CookId,
        int Status);

    private sealed record CreateMealOfferResponse(
        bool Success,
        Guid MealOfferId);

    private sealed record CreateMealPortionResponse(
        bool Success,
        Guid MealPortionId);

    private sealed record MealPortionActionResponse(
        bool Success);

    private sealed record ErrorResponse(
        string Code,
        string Message);
}
