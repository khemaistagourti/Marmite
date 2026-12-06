using Marmite.Application.Abstractions;
using Marmite.Domain.Orders;

namespace Marmite.Application.Orders.CompleteOrder;

public sealed record CompleteOrderCommand(
    Actor Actor,
    OrderId OrderId,
    string PickupCode);
