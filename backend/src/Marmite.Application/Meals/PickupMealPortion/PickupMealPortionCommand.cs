using Marmite.Domain.Meals;

namespace Marmite.Application.Meals.PickupMealPortion;

public sealed record PickupMealPortionCommand(
    MealPortion Portion);
