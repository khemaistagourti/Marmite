using Marmite.Application.Abstractions;
using Marmite.Domain.Meals;

namespace Marmite.Application.Orders.CreateOrder;

public sealed record CreateOrderCommand(
    Actor Actor,
    MealId OfferId,
    int Quantity);
