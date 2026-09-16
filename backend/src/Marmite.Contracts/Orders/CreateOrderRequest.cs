using System;

namespace Marmite.Contracts.Orders;

public sealed record CreateOrderRequest(
    Guid MealId,
    int Quantity);
