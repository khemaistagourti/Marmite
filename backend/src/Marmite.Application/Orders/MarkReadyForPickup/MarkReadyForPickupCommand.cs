using Marmite.Application.Abstractions;
using Marmite.Domain.Orders;

namespace Marmite.Application.Orders.MarkReadyForPickup;

public sealed record MarkReadyForPickupCommand(
    Actor Actor,
    OrderId OrderId);
