using Marmite.Domain.Meals;

namespace Marmite.Contracts.Offers;

public sealed record PickupPointRequest(
    string Label,
    string Address,
    double Latitude,
    double Longitude);

public sealed record PickupWindowRequest(
    DateTimeOffset From,
    DateTimeOffset To);

public sealed record CreateOfferRequest(
    string Title,
    string? Description,
    MealType Type,
    int AvailableQuantity,
    decimal Price,
    IReadOnlyList<Allergen>? Allergens,
    string? StorageInfo,
    PickupPointRequest? PickupPoint,
    PickupWindowRequest PickupWindow,
    IReadOnlyList<ServingContainerType>? Containers,
    IReadOnlyList<UtensilType>? Utensils);
