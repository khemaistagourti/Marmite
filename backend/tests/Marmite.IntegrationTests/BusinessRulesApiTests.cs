using System.Net;
using System.Text.Json;

namespace Marmite.IntegrationTests;

/// <summary>
/// Parcours complets à travers HTTP : authentification, cloisonnement, commande, retrait,
/// annulation et administration (BR-030..034, BR-410..415, BR-543/544).
/// </summary>
public sealed class BusinessRulesApiTests : IClassFixture<MarmiteApiFactory>
{
    private const double Lat = 48.8566;
    private const double Lng = 2.3522;

    private readonly ApiClient _api;

    public BusinessRulesApiTests(MarmiteApiFactory factory)
    {
        _api = new ApiClient(factory.CreateClient());
    }

    private async Task<string> Customer() => await _api.LoginAsync("client@marmite.test");
    private async Task<string> Cook() => await _api.LoginAsync("vendeur@marmite.test");
    private async Task<string> Admin() => await _api.LoginAsync(MarmiteApiFactory.AdminEmail, MarmiteApiFactory.AdminPassword);

    /// <summary>Publie une offre propre au test, pour ne pas dépendre du stock des autres tests.</summary>
    private async Task<Guid> PublishOffer(string cookToken, int quantity = 5, decimal price = 6m)
    {
        var response = await _api.Post(
            "/api/cook/offers",
            new
            {
                title = "Offre " + Guid.NewGuid().ToString("N")[..6],
                description = "Test",
                type = "MainDish",
                availableQuantity = quantity,
                price,
                allergens = new[] { "Milk" },
                storageInfo = "Au frais",
                pickupPoint = new { label = "Chez moi", address = "1 rue Test, Paris", latitude = Lat, longitude = Lng },
                pickupWindow = new { from = DateTimeOffset.UtcNow.AddMinutes(-1), to = DateTimeOffset.UtcNow.AddDays(2) },
                containers = new[] { "FoodBox" },
                utensils = new[] { "Fork" }
            },
            cookToken);

        Assert.Equal(HttpStatusCode.Created, response.Status);

        return response.Guid("id");
    }

    private async Task<ApiResponse> Order(string token, Guid offerId, int quantity)
        => await _api.Post("/api/orders", new { offerId, quantity }, token);

    private async Task<Guid> ReadyOrder(string customer, string cook, Guid offerId, int quantity = 1)
    {
        var order = await Order(customer, offerId, quantity);
        var id = order.Guid("id");

        Assert.Equal(HttpStatusCode.OK, (await _api.Post($"/api/orders/{id}/pay", new { method = "Card" }, customer)).Status);
        Assert.Equal(HttpStatusCode.OK, (await _api.Post($"/api/orders/{id}/allocate", new { quantity }, cook)).Status);
        Assert.Equal(HttpStatusCode.OK, (await _api.Post($"/api/orders/{id}/confirm", null, cook)).Status);
        Assert.Equal(HttpStatusCode.OK, (await _api.Post($"/api/orders/{id}/ready", null, cook)).Status);

        return id;
    }

    [Fact]
    public async Task Health_is_open_and_everything_else_requires_authentication()
    {
        Assert.Equal(HttpStatusCode.OK, (await _api.Get("/api/health")).Status);
        Assert.Equal(HttpStatusCode.Unauthorized, (await _api.Get("/api/orders/mine")).Status);
        Assert.Equal(HttpStatusCode.Unauthorized, (await _api.Get("/api/admin/cooks")).Status);
        Assert.Equal(HttpStatusCode.Unauthorized, (await _api.Get("/api/orders/mine", "abc.def.ghi")).Status);
    }

    [Fact]
    public async Task Wrong_credentials_are_refused_with_a_generic_message()
    {
        var unknown = await _api.Post("/api/auth/login", new { email = "inconnu@marmite.test", password = "azertyuiop" });
        var wrong = await _api.Post("/api/auth/login", new { email = "client@marmite.test", password = "azertyuiop" });

        Assert.Equal(HttpStatusCode.Unauthorized, unknown.Status);
        Assert.Equal(HttpStatusCode.Unauthorized, wrong.Status);
        Assert.Equal("Auth.InvalidCredentials", wrong.Code);
        Assert.Equal(unknown.Text("message"), wrong.Text("message"));
    }

    [Fact]
    public async Task Search_requires_a_location_and_returns_nearby_offers_nearest_first()
    {
        Assert.Equal(HttpStatusCode.BadRequest, (await _api.Get("/api/offers")).Status);

        var search = await _api.Get($"/api/offers?latitude={Lat}&longitude={Lng}");

        Assert.Equal(HttpStatusCode.OK, search.Status);

        var distances = search.Body.EnumerateArray().Select(o => o.GetProperty("distanceKm").GetDouble()).ToList();

        Assert.NotEmpty(distances);
        Assert.True(distances.All(d => d <= 5.0));
        Assert.True(distances.SequenceEqual(distances.OrderBy(d => d)));
    }

    [Fact]
    public async Task Order_lifecycle_through_http_with_pickup_code_visible_only_to_the_customer()
    {
        var customer = await Customer();
        var cook = await Cook();
        var offerId = await PublishOffer(cook, quantity: 5, price: 4.5m);

        var created = await Order(customer, offerId, 2);
        Assert.Equal(HttpStatusCode.Created, created.Status);

        var orderId = created.Guid("id");
        var code = created.Text("pickupCode");

        Assert.Equal(6, code.Length);
        Assert.NotEqual(orderId.ToString(), code);
        Assert.Equal(9.0m, created.Body.GetProperty("totalPrice").GetDecimal());

        // BR-414 : le stock est réservé dès la création.
        Assert.Equal(3, (await _api.Get($"/api/offers/{offerId}")).Body.GetProperty("availableQuantity").GetInt32());

        // BR-412 : le vendeur ne voit pas le code.
        var asCook = await _api.Get($"/api/orders/{orderId}", cook);
        Assert.Equal(HttpStatusCode.OK, asCook.Status);
        Assert.False(asCook.Body.TryGetProperty("pickupCode", out _));

        Assert.Equal(HttpStatusCode.OK, (await _api.Post($"/api/orders/{orderId}/pay", new { method = "MealVoucher" }, customer)).Status);
        Assert.Equal(HttpStatusCode.OK, (await _api.Post($"/api/orders/{orderId}/allocate", new { quantity = 2 }, cook)).Status);
        Assert.Equal(HttpStatusCode.OK, (await _api.Post($"/api/orders/{orderId}/confirm", null, cook)).Status);
        Assert.Equal(HttpStatusCode.OK, (await _api.Post($"/api/orders/{orderId}/ready", null, cook)).Status);

        var wrong = code == "000000" ? "111111" : "000000";
        var rejected = await _api.Post($"/api/orders/{orderId}/complete", new { pickupCode = wrong }, cook);
        Assert.Equal("Order.InvalidPickupCode", rejected.Code);

        var done = await _api.Post($"/api/orders/{orderId}/complete", new { pickupCode = code }, cook);
        Assert.Equal(HttpStatusCode.OK, done.Status);
        Assert.Equal("Completed", done.Text("status"));

        var events = await _api.Get($"/api/orders/{orderId}/events", customer);
        Assert.True(events.Body.GetArrayLength() >= 5);
    }

    [Fact]
    public async Task Roles_and_ownership_are_enforced_by_the_server()
    {
        var customer = await Customer();
        var cook = await Cook();
        var otherCook = await _api.LoginAsync("nadia@marmite.test");
        var offerId = await PublishOffer(cook);
        var orderId = (await Order(customer, offerId, 1)).Guid("id");

        Assert.Equal(HttpStatusCode.Forbidden, (await _api.Get("/api/cook/offers", customer)).Status);
        Assert.Equal(HttpStatusCode.Forbidden, (await _api.Get("/api/admin/cooks", cook)).Status);
        Assert.Equal(HttpStatusCode.Forbidden, (await _api.Get("/api/admin/orders", customer)).Status);

        // Un vendeur ne commande pas ; un autre vendeur ne voit pas la commande.
        Assert.Equal(HttpStatusCode.Forbidden, (await Order(cook, offerId, 1)).Status);
        Assert.Equal(HttpStatusCode.NotFound, (await _api.Get($"/api/orders/{orderId}", otherCook)).Status);
        Assert.Equal(HttpStatusCode.Forbidden, (await _api.Post($"/api/orders/{orderId}/pay", new { method = "Card" }, cook)).Status);
    }

    [Fact]
    public async Task Cancelling_a_paid_order_refunds_it_and_releases_the_stock()
    {
        var customer = await Customer();
        var offerId = await PublishOffer(await Cook(), quantity: 4);
        var orderId = (await Order(customer, offerId, 3)).Guid("id");

        await _api.Post($"/api/orders/{orderId}/pay", new { method = "Card" }, customer);
        var cancelled = await _api.Post($"/api/orders/{orderId}/cancel", null, customer);

        Assert.Equal(HttpStatusCode.OK, cancelled.Status);
        Assert.Equal("Cancelled", cancelled.Text("status"));
        Assert.Equal("Refunded", cancelled.Text("paymentStatus"));
        Assert.Equal(4, (await _api.Get($"/api/offers/{offerId}")).Body.GetProperty("availableQuantity").GetInt32());
    }

    [Fact]
    public async Task Ordering_more_than_the_stock_is_refused()
    {
        var offerId = await PublishOffer(await Cook(), quantity: 2);

        var response = await Order(await Customer(), offerId, 3);

        Assert.Equal(HttpStatusCode.BadRequest, response.Status);
        Assert.Equal(2, (await _api.Get($"/api/offers/{offerId}")).Body.GetProperty("availableQuantity").GetInt32());
    }

    [Fact]
    public async Task Pickup_code_is_locked_after_five_failures()
    {
        var customer = await Customer();
        var cook = await Cook();
        var orderId = await ReadyOrder(customer, cook, await PublishOffer(cook));
        var code = (await _api.Get($"/api/orders/{orderId}", customer)).Text("pickupCode");
        var wrong = code == "000000" ? "111111" : "000000";

        for (var i = 0; i < 5; i++)
        {
            Assert.Equal("Order.InvalidPickupCode", (await _api.Post($"/api/orders/{orderId}/complete", new { pickupCode = wrong }, cook)).Code);
        }

        var locked = await _api.Post($"/api/orders/{orderId}/complete", new { pickupCode = code }, cook);

        Assert.Equal("Order.PickupCodeLocked", locked.Code);
    }

    [Fact]
    public async Task Suspending_an_account_takes_effect_immediately_on_existing_tokens()
    {
        var email = $"suspendu.{Guid.NewGuid():N}@marmite.test";
        var registered = await _api.Post("/api/auth/register", new { email, password = "motdepasse1", displayName = "Suspendu", role = "Customer" });
        Assert.Equal(HttpStatusCode.Created, registered.Status);

        var token = registered.Text("accessToken");
        var userId = registered.Body.GetProperty("user").GetProperty("id").GetGuid();
        var offerId = await PublishOffer(await Cook());

        Assert.Equal(HttpStatusCode.Created, (await Order(token, offerId, 1)).Status);

        var admin = await Admin();
        Assert.Equal(HttpStatusCode.OK, (await _api.Post($"/api/admin/users/{userId}/suspend", null, admin)).Status);

        Assert.Equal(HttpStatusCode.Forbidden, (await Order(token, offerId, 1)).Status);
    }

    [Fact]
    public async Task A_new_cook_cannot_publish_until_an_admin_activates_the_account()
    {
        var email = $"nouveau.{Guid.NewGuid():N}@marmite.test";
        var registered = await _api.Post("/api/auth/register", new
        {
            email,
            password = "motdepasse1",
            displayName = "Nouveau vendeur",
            role = "Cook",
            cook = new { businessName = "Cuisine du test", activityType = "HomeCook", address = "3 rue Test, Paris", latitude = Lat, longitude = Lng, registrationNumber = "123" }
        });

        Assert.Equal(HttpStatusCode.Created, registered.Status);

        var token = registered.Text("accessToken");
        var cookId = registered.Body.GetProperty("user").GetProperty("cookId").GetGuid();

        var offer = new
        {
            title = "Plat",
            description = "",
            type = "MainDish",
            availableQuantity = 3,
            price = 5m,
            allergens = Array.Empty<string>(),
            storageInfo = "Au frais",
            pickupPoint = new { label = "L", address = "A", latitude = Lat, longitude = Lng },
            pickupWindow = new { from = DateTimeOffset.UtcNow, to = DateTimeOffset.UtcNow.AddDays(1) },
            containers = new[] { "FoodBox" },
            utensils = Array.Empty<string>()
        };

        Assert.Equal("Cook.NotAuthorized", (await _api.Post("/api/cook/offers", offer, token)).Code);

        var admin = await Admin();
        Assert.Equal(HttpStatusCode.OK, (await _api.Post($"/api/admin/cooks/{cookId}/activate", null, admin)).Status);

        Assert.Equal(HttpStatusCode.Created, (await _api.Post("/api/cook/offers", offer, token)).Status);
    }

    [Fact]
    public async Task Self_registration_cannot_create_an_administrator()
    {
        var response = await _api.Post("/api/auth/register", new
        {
            email = $"pirate.{Guid.NewGuid():N}@marmite.test",
            password = "motdepasse1",
            displayName = "Pirate",
            role = "Admin"
        });

        Assert.Equal(HttpStatusCode.BadRequest, response.Status);
    }
}
