using Marmite.Application.Orders;
using Marmite.SharedKernel.Primitives;

namespace Marmite.Application.Orders.CompleteOrder;

public sealed class CompleteOrderHandler
{
    private readonly IOrderRepository _orderRepository;

    public CompleteOrderHandler(
        IOrderRepository orderRepository)
    {
        _orderRepository = orderRepository;
    }

    public async Task<Result> Handle(
        CompleteOrderCommand command,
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

        var result = order.Complete(
            command.PickupCode,
            DateTimeOffset.UtcNow);

        if (result.IsFailure)
        {
            return result;
        }

        await _orderRepository.SaveChangesAsync(
            cancellationToken);

        return Result.Success();
    }
}
