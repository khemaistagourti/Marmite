using Marmite.Domain.Meals;

namespace Marmite.Application.Meals.MarkMealPortionReadyForPickup;

public sealed record MarkMealPortionReadyForPickupCommand(
    MealPortion Portion);
