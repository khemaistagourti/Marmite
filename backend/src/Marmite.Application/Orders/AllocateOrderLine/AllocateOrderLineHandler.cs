using Marmite.Domain.Orders;
using Marmite.SharedKernel.Primitives;

namespace Marmite.Application.Orders.AllocateOrderLine;

public sealed class AllocateOrderLineHandler
{
    private readonly IOrderRepository _orderRepository;
    private readonly TimeProvider _time;

    public AllocateOrderLineHandler(
        IOrderRepository orderRepository,
        TimeProvider? time = null)
    {
        _orderRepository = orderRepository;
        _time = time ?? TimeProvider.System;
    }

    public async Task<Result> Handle(
        AllocateOrderLineCommand command,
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

        var result = order!.Allocate(command.Quantity);

        if (result.IsFailure)
        {
            return result;
        }

        order.AddEvent(
            OrderEventTypes.LineAllocated,
            _time.GetUtcNow(),
            command.Actor.DisplayName);

        await _orderRepository.SaveChangesAsync(
            cancellationToken);

        return Result.Success();
    }
}
