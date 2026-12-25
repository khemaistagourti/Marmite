using Marmite.Domain.Meals;

namespace Marmite.Application.Meals.ReserveMealQuantity;

public sealed record ReserveMealQuantityCommand(
    MealId MealOfferId,
    int Quantity);
