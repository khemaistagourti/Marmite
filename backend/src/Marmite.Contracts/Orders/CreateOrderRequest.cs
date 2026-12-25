namespace Marmite.Contracts.Orders;

public sealed record CreateOrderRequest(
    Guid OfferId,
    int Quantity);
