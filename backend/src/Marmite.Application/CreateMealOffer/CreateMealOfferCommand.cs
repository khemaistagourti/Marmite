using Marmite.Domain.Cooks;
using Marmite.Domain.Meals;

namespace Marmite.Application.Meals.CreateMealOffer;

public sealed record CreateMealOfferCommand(
    MealId MealOfferId,
    CookId CookId,
    MealType Type,
    int AvailableQuantity,
    decimal Price,
    IReadOnlyCollection<int>? Containers);
