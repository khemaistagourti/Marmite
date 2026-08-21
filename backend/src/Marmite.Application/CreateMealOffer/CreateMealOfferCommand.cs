using Marmite.Domain.Cooks;
using Marmite.Domain.Meals;
using System.Net;

namespace Marmite.Application.Meals.CreateMealOffer;

public sealed record CreateMealOfferCommand(
    MealId MealOfferId,
    CookId CookId,
    MealType Type,
    int AvailableQuantity);
