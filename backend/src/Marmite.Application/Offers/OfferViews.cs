using Marmite.Domain.Cooks;
using Marmite.Domain.Geo;
using Marmite.Domain.Meals;

namespace Marmite.Application.Offers;

public sealed record PickupPointView(
    string Label,
    string Address,
    double Latitude,
    double Longitude);

public sealed record PickupWindowView(
    DateTimeOffset From,
    DateTimeOffset To);

public sealed record CookRefView(
    Guid Id,
    string BusinessName,
    string ActivityType);

public sealed record OfferSummaryView(
    Guid Id,
    string Title,
    string Type,
    decimal Price,
    int AvailableQuantity,
    CookRefView Cook,
    PickupPointView PickupPoint,
    PickupWindowView PickupWindow,
    IReadOnlyList<string> Allergens,
    double? DistanceKm);

public sealed record OfferDetailView(
    Guid Id,
    string Title,
    string Type,
    decimal Price,
    int AvailableQuantity,
    CookRefView Cook,
    PickupPointView PickupPoint,
    PickupWindowView PickupWindow,
    IReadOnlyList<string> Allergens,
    double? DistanceKm,
    string Description,
    string? StorageInfo,
    IReadOnlyList<string> Containers,
    IReadOnlyList<string> Utensils,
    bool Withdrawn);

public static class OfferViewFactory
{
    /// <summary>
    /// Point de retrait de l'offre ; à défaut, l'adresse du vendeur (BR-691).
    /// </summary>
    public static PickupPoint PickupPointOf(MealOffer offer, Cook cook)
    {
        return offer.PickupPoint
            ?? new PickupPoint(
                cook.BusinessName,
                string.IsNullOrWhiteSpace(cook.Address) ? cook.BusinessName : cook.Address,
                cook.Latitude,
                cook.Longitude);
    }

    public static OfferSummaryView Summary(
        MealOffer offer,
        Cook cook,
        GeoPoint? from)
    {
        var point = PickupPointOf(offer, cook);

        double? distance = from is { } origin
            ? Math.Round(origin.DistanceKmTo(point.Location), 2)
            : null;

        var windowFrom = offer.PickupFrom ?? offer.CreatedAt;
        var windowTo = offer.PickupUntil ?? windowFrom.AddHours(4);

        return new OfferSummaryView(
            offer.Id.Value,
            offer.Title,
            offer.Type.ToString(),
            offer.Price,
            offer.AvailableQuantity,
            new CookRefView(
                cook.Id.Value,
                cook.BusinessName,
                cook.ActivityType.ToString()),
            new PickupPointView(
                point.Label,
                point.Address,
                point.Latitude,
                point.Longitude),
            new PickupWindowView(windowFrom, windowTo),
            offer.Allergens
                .Order()
                .Select(value => ((Allergen)value).ToString())
                .ToList(),
            distance);
    }

    public static OfferDetailView Detail(MealOffer offer, Cook cook)
    {
        var summary = Summary(offer, cook, null);

        return new OfferDetailView(
            summary.Id,
            summary.Title,
            summary.Type,
            summary.Price,
            summary.AvailableQuantity,
            summary.Cook,
            summary.PickupPoint,
            summary.PickupWindow,
            summary.Allergens,
            null,
            offer.Description,
            offer.StorageInfo,
            offer.ProvidedContainers
                .Order()
                .Select(value => ((ServingContainerType)value).ToString())
                .ToList(),
            offer.ProvidedUtensils
                .Order()
                .Select(value => ((UtensilType)value).ToString())
                .ToList(),
            offer.IsWithdrawn);
    }
}
