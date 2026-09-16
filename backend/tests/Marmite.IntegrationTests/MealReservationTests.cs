using Marmite.Domain.Meals;
using Marmite.Persistence.Database;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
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
     AvailableQuantity = 5,
     Price = 10m,
     Containers = new[] { 1 }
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
    public async Task Reserve_should_reject_quantity_above_available_quantity_without_changing_availability()
    {
        var client = _factory.CreateClient();

        var createResponse = await client.PostAsJsonAsync(
            "/api/meals",
            new
            {
                CookId = Guid.Parse(
                    "22222222-2222-2222-2222-222222222222"),
                Type = 1,
                AvailableQuantity = 5,
                Price = 10m,
                Containers = new[] { 1 }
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

        using var scope = _factory.Services.CreateScope();

        var dbContext = scope.ServiceProvider
            .GetRequiredService<MarmiteDbContext>();

        var offer = await dbContext.MealOffers
            .AsNoTracking()
            .SingleAsync(x => x.Id == new MealId(created.MealOfferId));

        Assert.Equal(5, offer.AvailableQuantity);
    }
    [Fact]
    public async Task Concurrent_reservations_should_not_oversell_available_quantity()
    {
        var client = _factory.CreateClient();

        var createResponse = await client.PostAsJsonAsync(
            "/api/meals",
            new
            {
                CookId = Guid.Parse(
                    "22222222-2222-2222-2222-222222222222"),
                Type = 1,
                AvailableQuantity = 1,
                Price = 10m,
                Containers = new[] { 1 }
            });

        Assert.Equal(HttpStatusCode.OK, createResponse.StatusCode);

        var created =
            await createResponse.Content
                .ReadFromJsonAsync<CreateMealOfferResponse>();

        Assert.NotNull(created);

        using var scope1 = _factory.Services.CreateScope();
        using var scope2 = _factory.Services.CreateScope();

        var db1 = scope1.ServiceProvider
            .GetRequiredService<MarmiteDbContext>();

        var db2 = scope2.ServiceProvider
            .GetRequiredService<MarmiteDbContext>();

        var offer1 = await db1.MealOffers
            .SingleAsync(x => x.Id == new MealId(created!.MealOfferId));

        var offer2 = await db2.MealOffers
            .SingleAsync(x => x.Id == new MealId(created.MealOfferId));

        Assert.True(offer1.ReserveQuantity(1).IsSuccess);
        Assert.True(offer2.ReserveQuantity(1).IsSuccess);

        await db1.SaveChangesAsync();

        await Assert.ThrowsAsync<DbUpdateConcurrencyException>(
            () => db2.SaveChangesAsync());

        var remaining = await db1.MealOffers
            .AsNoTracking()
            .SingleAsync(x => x.Id == new MealId(created.MealOfferId));

        Assert.Equal(0, remaining.AvailableQuantity);
    }
    private sealed record CreateMealOfferResponse(
        bool Success,
        Guid MealOfferId);
}
