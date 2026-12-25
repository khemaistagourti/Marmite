using Marmite.Application.Abstractions;
using Marmite.Application.Cooks;
using Marmite.Application.Meals;
using Marmite.Domain.Geo;
using Marmite.Domain.Meals;
using Marmite.SharedKernel.Primitives;

namespace Marmite.Application.Offers;

/// <summary>BR-231, BR-234 : le rayon par défaut est configurable.</summary>
public sealed class OfferSearchOptions
{
    public double DefaultRadiusKm { get; set; } = 5;

    public double MaxRadiusKm { get; set; } = 50;
}

public sealed record SearchOffersQuery(
    double? Latitude,
    double? Longitude,
    double? RadiusKm,
    MealType? Type,
    string? Text);

/// <summary>BR-235 : recherche des offres locales, de la plus proche à la plus éloignée.</summary>
public sealed class SearchOffersHandler
{
    private readonly IMealOfferQueries _offers;
    private readonly ICookQueries _cooks;
    private readonly OfferSearchOptions _options;
    private readonly TimeProvider _time;

    public SearchOffersHandler(
        IMealOfferQueries offers,
        ICookQueries cooks,
        OfferSearchOptions options,
        TimeProvider? time = null)
    {
        _offers = offers;
        _cooks = cooks;
        _options = options;
        _time = time ?? TimeProvider.System;
    }

    public async Task<Result<IReadOnlyList<OfferSummaryView>>> Handle(
        SearchOffersQuery query,
        CancellationToken cancellationToken)
    {
        // BR-232 : la position du client est nécessaire.
        if (query.Latitude is null || query.Longitude is null)
        {
            return Fail("Offers.LocationRequired", "The customer location is required.");
        }

        GeoPoint origin;

        try
        {
            origin = new GeoPoint(query.Latitude.Value, query.Longitude.Value);
        }
        catch (ArgumentOutOfRangeException)
        {
            return Fail("Offers.InvalidLocation", "The location is not valid.");
        }

        var radius = query.RadiusKm ?? _options.DefaultRadiusKm;

        if (!double.IsFinite(radius) || radius <= 0)
        {
            return Fail("Offers.InvalidRadius", "The radius must be greater than zero.");
        }

        radius = Math.Min(radius, _options.MaxRadiusKm);

        var now = _time.GetUtcNow();
        var offers = await _offers.ListOrderableAsync(cancellationToken);

        var cooks = (await _cooks.GetManyAsync(
                offers.Select(o => o.CookId).Distinct().ToList(),
                cancellationToken))
            .ToDictionary(c => c.Id);

        var text = query.Text?.Trim();

        var results = new List<OfferSummaryView>();

        foreach (var offer in offers)
        {
            // BR-103, BR-207 : seuls les vendeurs actifs sont proposés.
            if (!cooks.TryGetValue(offer.CookId, out var cook) || !cook.CanSell)
            {
                continue;
            }

            if (query.Type is { } type && offer.Type != type)
            {
                continue;
            }

            // BR-677 : un créneau terminé n'est plus proposé.
            if (offer.PickupUntil is { } until && until <= now)
            {
                continue;
            }

            var view = OfferViewFactory.Summary(offer, cook, origin);

            // BR-231, BR-233 : seules les offres du périmètre sont locales.
            if (view.DistanceKm is not { } distance || distance > radius)
            {
                continue;
            }

            if (!string.IsNullOrEmpty(text) &&
                !view.Title.Contains(text, StringComparison.OrdinalIgnoreCase) &&
                !view.Cook.BusinessName.Contains(text, StringComparison.OrdinalIgnoreCase) &&
                !offer.Description.Contains(text, StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            results.Add(view);
        }

        return Result<IReadOnlyList<OfferSummaryView>>.Success(
            results.OrderBy(v => v.DistanceKm).ThenBy(v => v.Title).ToList());
    }

    private static Result<IReadOnlyList<OfferSummaryView>> Fail(string code, string message)
        => Result<IReadOnlyList<OfferSummaryView>>.Failure(new Error(code, message));
}

/// <summary>Détail public d'une offre.</summary>
public sealed class GetOfferHandler
{
    private readonly IMealOfferRepository _offers;
    private readonly ICookRepository _cooks;

    public GetOfferHandler(
        IMealOfferRepository offers,
        ICookRepository cooks)
    {
        _offers = offers;
        _cooks = cooks;
    }

    public async Task<Result<OfferDetailView>> Handle(
        MealId offerId,
        Actor? viewer,
        CancellationToken cancellationToken)
    {
        var offer = await _offers.GetByIdAsync(offerId, cancellationToken);

        var cook = offer is null
            ? null
            : await _cooks.GetByIdAsync(offer.CookId, cancellationToken);

        // Une offre d'un vendeur non autorisé n'est visible que de son vendeur
        // et d'un administrateur (BR-207).
        var privileged = viewer is not null
            && (viewer.IsAdmin || (viewer.IsCook && viewer.CookId == offer?.CookId));

        if (offer is null || cook is null || (!cook.CanSell && !privileged))
        {
            return Result<OfferDetailView>.Failure(
                new Error("Offer.NotFound", "Offer was not found."));
        }

        return Result<OfferDetailView>.Success(OfferViewFactory.Detail(offer, cook));
    }
}

/// <summary>Offres du vendeur connecté.</summary>
public sealed class ListCookOffersHandler
{
    private readonly IMealOfferQueries _offers;
    private readonly ICookRepository _cooks;

    public ListCookOffersHandler(
        IMealOfferQueries offers,
        ICookRepository cooks)
    {
        _offers = offers;
        _cooks = cooks;
    }

    public async Task<Result<IReadOnlyList<OfferDetailView>>> Handle(
        Actor actor,
        CancellationToken cancellationToken)
    {
        if (!actor.IsCook)
        {
            return Result<IReadOnlyList<OfferDetailView>>.Failure(
                new Error("Auth.Forbidden", "This action is reserved to cooks."));
        }

        var cook = await _cooks.GetByIdAsync(actor.CookId!.Value, cancellationToken);

        if (cook is null)
        {
            return Result<IReadOnlyList<OfferDetailView>>.Failure(
                new Error("Cook.NotAuthorized", "Cook profile was not found."));
        }

        var offers = await _offers.ListByCookAsync(cook.Id, cancellationToken);

        return Result<IReadOnlyList<OfferDetailView>>.Success(
            offers
                .OrderByDescending(o => o.CreatedAt)
                .Select(o => OfferViewFactory.Detail(o, cook))
                .ToList());
    }
}
