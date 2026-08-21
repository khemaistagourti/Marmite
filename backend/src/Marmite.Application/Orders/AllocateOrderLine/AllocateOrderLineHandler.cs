using Marmite.Application.Orders;
using Marmite.SharedKernel.Primitives;

namespace Marmite.Application.Orders.AllocateOrderLine;

public sealed class AllocateOrderLineHandler
{
    private readonly IOrderRepository _orderRepository;

    public AllocateOrderLineHandler(
        IOrderRepository orderRepository)
    {
        _orderRepository = orderRepository;
    }

    public async Task<Result> Handle(
        AllocateOrderLineCommand command,
        CancellationToken cancellationToken)
    {
        var order = await _orderRepository.GetByPickupCodeAsync(
            command.PickupCode,
            cancellationToken);

        if (order is null)
        {
            return Result.Failure(
                new Error(
                    "Order.NotFound",
                    "Order was not found."));
        }

        var result = order.Line.Allocate(command.Quantity);

        if (result.IsFailure)
        {
            return result;
        }

        await _orderRepository.SaveChangesAsync(
            cancellationToken);

        return Result.Success();
    }
}
