using Marmite.Domain.Orders;

namespace Marmite.Application.Orders.AllocateOrderLine;

public sealed record AllocateOrderLineCommand(
    string PickupCode,
    int Quantity);
