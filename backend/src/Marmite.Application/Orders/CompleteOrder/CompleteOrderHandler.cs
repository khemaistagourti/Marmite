using Marmite.Domain.Orders;
using Marmite.SharedKernel.Primitives;

namespace Marmite.Application.Orders.CompleteOrder;

public sealed class CompleteOrderHandler
{
    private readonly IOrderRepository _orderRepository;
    private readonly TimeProvider _time;

    public CompleteOrderHandler(
        IOrderRepository orderRepository,
        TimeProvider? time = null)
    {
        _orderRepository = orderRepository;
        _time = time ?? TimeProvider.System;
    }

    public async Task<Result> Handle(
        CompleteOrderCommand command,
        CancellationToken cancellationToken)
    {
        var order = await _orderRepository.GetByIdAsync(
            command.OrderId,
            cancellationToken);

        var access = OrderAccess.CheckCook(order, command.Actor, requireSelling: true);

        if (access.IsFailure)
        {
            return access;
        }

        var now = _time.GetUtcNow();

        var result = order!.Complete(
            command.PickupCode,
            now);

        if (result.IsSuccess)
        {
            order.AddEvent(
                OrderEventTypes.Completed,
                now,
                command.Actor.DisplayName);
        }
        else if (result.Error.Code == "Order.InvalidPickupCode")
        {
            // BR-406 : chaque essai invalide est compté et tracé.
            order.AddEvent(
                OrderEventTypes.PickupCodeRejected,
                now,
                command.Actor.DisplayName);
        }
        else if (result.Error.Code is not
            ("Order.PickupWindowExpired" or "Order.PickupCodeLocked"))
        {
            return result;
        }

        // Les essais invalides et le passage à Expired constatés ici doivent persister
        // même lorsque la remise est refusée.
        await _orderRepository.SaveChangesAsync(
            cancellationToken);

        return result;
    }
}
