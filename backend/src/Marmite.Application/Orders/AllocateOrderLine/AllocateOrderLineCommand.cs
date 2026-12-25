using Marmite.Application.Abstractions;
using Marmite.Domain.Orders;

namespace Marmite.Application.Orders.AllocateOrderLine;

public sealed record AllocateOrderLineCommand(
    Actor Actor,
    OrderId OrderId,
    int Quantity);
