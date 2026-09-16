namespace Marmite.Contracts.Meals;

public sealed record CreateMealOfferRequest(
    Guid CookId,
    int Type,
    int AvailableQuantity,
    decimal Price,
    IReadOnlyCollection<int> Containers);
