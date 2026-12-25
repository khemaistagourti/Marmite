using Marmite.Domain.Meals;

namespace Marmite.Application.Meals.ReserveMealPortion;

public sealed record ReserveMealPortionCommand(
    MealPortion Portion);
