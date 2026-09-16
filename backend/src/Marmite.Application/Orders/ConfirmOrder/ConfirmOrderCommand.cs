namespace Marmite.Application.Orders.ConfirmOrder;

public sealed record ConfirmOrderCommand(
    string PickupCode);
