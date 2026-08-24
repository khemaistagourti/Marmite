namespace Marmite.Contracts.Meals;

public sealed record CreateMealOfferRequest(
    Guid CookId,
    int Type,
    int AvailableQuantity,
    IReadOnlyCollection<int> Containers);