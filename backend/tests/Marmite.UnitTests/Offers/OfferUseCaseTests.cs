using Marmite.Application.Offers;
using Marmite.Domain.Meals;
using Marmite.UnitTests.Support;

namespace Marmite.UnitTests.Offers;

/// <summary>BR-231..235, BR-675..677 : recherche locale, publication, retrait d'offre.</summary>
public sealed class OfferUseCaseTests
{
    private readonly TestWorld _w = new();

    private static readonly CancellationToken Ct = CancellationToken.None;

    private SearchOffersHandler Search(OfferSearchOptions? options = null)
        => new(_w.Offers, _w.Cooks, options ?? new OfferSearchOptions(), _w.Time);

    private PublishOfferHandler Publish => new(_w.Offers, _w.Cooks, _w.Time);
    private WithdrawOfferHandler Withdraw => new(_w.Offers);

    private static SearchOffersQuery Near(double lat = 48.8566, double lng = 2.3522, double? radius = null,
        MealType? type = null, string? text = null) => new(lat, lng, radius, type, text);

    private PublishOfferCommand NewOffer(Marmite.Application.Abstractions.Actor actor, int qty = 5, decimal price = 6m,
        IReadOnlyCollection<ServingContainerType>? containers = null) => new(
        actor, "Plat du jour", "Bon et chaud", MealType.MainDish, qty, price,
        [Allergen.Milk], "Au frais",
        new PickupPointInput("Chez moi", "1 rue Test", 48.8566, 2.3522),
        _w.Time.GetUtcNow().AddHours(1), _w.Time.GetUtcNow().AddHours(3),
        containers ?? [ServingContainerType.FoodBox], [UtensilType.Fork]);

    // ---------- Recherche ----------

    [Fact]
    public async Task Search_requires_a_location()
    {
        var result = await Search().Handle(new SearchOffersQuery(null, null, null, null, null), Ct);

        Assert.Equal("Offers.LocationRequired", result.Error.Code);
    }

    [Fact]
    public async Task Search_rejects_invalid_coordinates_and_radius()
    {
        Assert.Equal("Offers.InvalidLocation", (await Search().Handle(Near(lat: 123), Ct)).Error.Code);
        Assert.Equal("Offers.InvalidRadius", (await Search().Handle(Near(radius: 0), Ct)).Error.Code);
        Assert.Equal("Offers.InvalidRadius", (await Search().Handle(Near(radius: -3), Ct)).Error.Code);
    }

    [Fact]
    public async Task Search_uses_5_km_by_default_and_a_configurable_radius()
    {
        var (_, farCook) = _w.AddCook("loin@test.fr", active: true, latitude: 48.9300, longitude: 2.3522);
        var far = _w.AddOffer(farCook);
        var near = _w.AddOffer();

        var byDefault = (await Search().Handle(Near(), Ct)).Value;
        var wide = (await Search().Handle(Near(radius: 20), Ct)).Value;
        var tiny = (await Search().Handle(Near(radius: 0.5), Ct)).Value;

        Assert.True(byDefault.Any(o => o.Id == near.Id.Value));
        Assert.False(byDefault.Any(o => o.Id == far.Id.Value));
        Assert.True(wide.Any(o => o.Id == far.Id.Value));
        Assert.True(tiny.Any(o => o.Id == near.Id.Value));
    }

    [Fact]
    public async Task Search_radius_is_capped_by_the_configured_maximum()
    {
        var (_, farCook) = _w.AddCook("tres.loin@test.fr", active: true, latitude: 49.5, longitude: 2.3522);
        var far = _w.AddOffer(farCook);

        var result = (await Search(new OfferSearchOptions { MaxRadiusKm = 50 }).Handle(Near(radius: 500), Ct)).Value;

        Assert.False(result.Any(o => o.Id == far.Id.Value));
    }

    [Fact]
    public async Task Search_is_sorted_from_nearest_to_farthest()
    {
        var (_, c1) = _w.AddCook("c1@test.fr", active: true, latitude: 48.8700, longitude: 2.3522);
        var (_, c2) = _w.AddCook("c2@test.fr", active: true, latitude: 48.8600, longitude: 2.3522);
        _w.AddOffer(c1);
        _w.AddOffer(c2);
        _w.AddOffer();

        var distances = (await Search().Handle(Near(), Ct)).Value.Select(o => o.DistanceKm!.Value).ToList();

        Assert.Equal(3, distances.Count);
        Assert.True(distances.SequenceEqual(distances.OrderBy(d => d)));
    }

    [Fact]
    public async Task Search_excludes_inactive_cooks_withdrawn_offers_sold_out_offers_and_ended_windows()
    {
        var (_, pending) = _w.AddCook("attente@test.fr", active: false);
        var (_, suspended) = _w.AddCook("susp@test.fr", active: true);
        suspended.Suspend();

        var ok = _w.AddOffer();
        var ofPending = _w.AddOffer(pending);
        var ofSuspended = _w.AddOffer(suspended);
        var withdrawn = _w.AddOffer();
        withdrawn.Withdraw();
        var soldOut = _w.AddOffer(quantity: 1);
        soldOut.ReserveQuantity(1);
        var ended = _w.AddOffer(windowLength: TimeSpan.FromHours(1));
        _w.Time.Advance(TimeSpan.FromHours(2));

        // « ok » a une fenêtre de 7 jours : toujours valable ; « ended » est terminé.
        var ids = (await Search().Handle(Near(), Ct)).Value.Select(o => o.Id).ToList();

        Assert.Contains(ok.Id.Value, ids);
        Assert.DoesNotContain(ofPending.Id.Value, ids);
        Assert.DoesNotContain(ofSuspended.Id.Value, ids);
        Assert.DoesNotContain(withdrawn.Id.Value, ids);
        Assert.DoesNotContain(soldOut.Id.Value, ids);
        Assert.DoesNotContain(ended.Id.Value, ids);
    }

    [Fact]
    public async Task Search_filters_by_type_and_text()
    {
        var main = _w.AddOffer();
        var soup = MealOffer.Create(MealId.New(), _w.CookEntity.Id, MealType.Soup, 5, 3m);
        soup.Describe("Velouté", "Potimarron", null);
        soup.SetPickup(new PickupPoint("P", "A", 48.8566, 2.3522), _w.Time.GetUtcNow().AddMinutes(-1), _w.Time.GetUtcNow().AddDays(1));
        soup.AddContainer(ServingContainerType.SoupContainer);
        _w.Store.Offers[soup.Id] = soup;

        var onlySoup = (await Search().Handle(Near(type: MealType.Soup), Ct)).Value;
        var byText = (await Search().Handle(Near(text: "potimarron"), Ct)).Value;

        Assert.Single(onlySoup);
        Assert.Equal(soup.Id.Value, onlySoup[0].Id);
        Assert.Single(byText);
        Assert.Equal(2, (await Search().Handle(Near(), Ct)).Value.Count);
        Assert.True(main.Id != soup.Id);
    }

    // ---------- Détail ----------

    [Fact]
    public async Task Offer_of_a_non_active_cook_is_visible_only_to_that_cook_and_to_admins()
    {
        var (pendingActor, pending) = _w.AddCook("attente2@test.fr", active: false);
        var offer = _w.AddOffer(pending);
        var handler = new GetOfferHandler(_w.Offers, _w.Cooks);

        Assert.Equal("Offer.NotFound", (await handler.Handle(offer.Id, null, Ct)).Error.Code);
        Assert.Equal("Offer.NotFound", (await handler.Handle(offer.Id, _w.Customer, Ct)).Error.Code);
        Assert.Equal("Offer.NotFound", (await handler.Handle(offer.Id, _w.OtherCook, Ct)).Error.Code);
        Assert.True((await handler.Handle(offer.Id, pendingActor, Ct)).IsSuccess);
        Assert.True((await handler.Handle(offer.Id, _w.Admin, Ct)).IsSuccess);
    }

    // ---------- Publication et retrait ----------

    [Fact]
    public async Task Active_cook_can_publish_an_offer_with_its_pickup_point()
    {
        var result = await Publish.Handle(NewOffer(_w.Cook), Ct);

        Assert.True(result.IsSuccess, result.IsFailure ? result.Error.Code : "");
        Assert.Equal("Plat du jour", result.Value.Title);
        Assert.Equal(5, result.Value.AvailableQuantity);
        Assert.Equal(1, _w.Store.Offers.Count);
        Assert.Equal(_w.CookEntity.Id, _w.Store.Offers.Values.Single().CookId);
    }

    [Fact]
    public async Task Customer_admin_and_not_yet_validated_cook_cannot_publish()
    {
        var (pendingActor, _) = _w.AddCook("p@test.fr", active: false);

        Assert.Equal("Auth.Forbidden", (await Publish.Handle(NewOffer(_w.Customer), Ct)).Error.Code);
        Assert.Equal("Auth.Forbidden", (await Publish.Handle(NewOffer(_w.Admin), Ct)).Error.Code);
        Assert.Equal("Cook.NotAuthorized", (await Publish.Handle(NewOffer(pendingActor), Ct)).Error.Code);
        Assert.Equal(0, _w.Store.Offers.Count);
    }

    [Fact]
    public async Task Publish_rejects_invalid_quantity_price_window_and_missing_safety_items()
    {
        Assert.Equal("Offer.InvalidInput", (await Publish.Handle(NewOffer(_w.Cook, qty: 0), Ct)).Error.Code);
        Assert.Equal("Offer.InvalidInput", (await Publish.Handle(NewOffer(_w.Cook, price: 0m), Ct)).Error.Code);

        var backwards = NewOffer(_w.Cook) with
        {
            PickupFrom = _w.Time.GetUtcNow().AddHours(3),
            PickupUntil = _w.Time.GetUtcNow().AddHours(1)
        };
        Assert.Equal("Offer.InvalidInput", (await Publish.Handle(backwards, Ct)).Error.Code);

        var noContainer = await Publish.Handle(NewOffer(_w.Cook, containers: []), Ct);
        Assert.Equal("Offer.MissingSafetyRequirements", noContainer.Error.Code);
        Assert.Equal(0, _w.Store.Offers.Count);
    }

    [Fact]
    public async Task Only_the_owner_cook_can_withdraw_an_offer_and_it_leaves_the_search()
    {
        var offer = _w.AddOffer();

        Assert.True((await Withdraw.Handle(_w.OtherCook, offer.Id, Ct)).IsFailure);
        Assert.True((await Withdraw.Handle(_w.Customer, offer.Id, Ct)).IsFailure);
        Assert.False(offer.IsWithdrawn);

        Assert.True((await Withdraw.Handle(_w.Cook, offer.Id, Ct)).IsSuccess);
        Assert.True(offer.IsWithdrawn);
        Assert.Equal(0, (await Search().Handle(Near(), Ct)).Value.Count);
    }
}
