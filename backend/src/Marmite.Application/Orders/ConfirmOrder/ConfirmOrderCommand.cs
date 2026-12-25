using Marmite.Application.Abstractions;
using Marmite.Domain.Orders;

namespace Marmite.Application.Orders.ConfirmOrder;

public sealed record ConfirmOrderCommand(
    Actor Actor,
    OrderId OrderId);
