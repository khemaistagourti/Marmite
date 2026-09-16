namespace Marmite.Contracts.Orders;

public sealed record GetOrderResponse(
    string PickupCode,
    string Status,
    int Quantity,
    int AllocatedQuantity);
