using Marmite.Domain.Meals;

namespace Marmite.Application.Meals.CreateMealPortion;

public sealed record CreateMealPortionCommand(
    MealPortionId MealPortionId,
    MealOffer Offer);
