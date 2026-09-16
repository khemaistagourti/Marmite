namespace Marmite.Application.Orders.CompleteOrder;

public sealed record CompleteOrderCommand(
    string PickupCode);
