using Marmite.Domain.Meals;

namespace Marmite.Application.Orders.CreateOrder;

public sealed record CreateOrderCommand(
    MealId MealId,
    int Quantity);
