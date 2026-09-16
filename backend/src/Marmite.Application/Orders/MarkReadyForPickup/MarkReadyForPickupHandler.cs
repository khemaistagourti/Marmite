using Marmite.Application.Orders;
using Marmite.SharedKernel.Primitives;

namespace Marmite.Application.Orders.MarkReadyForPickup;

public sealed class MarkReadyForPickupHandler
{
    private readonly IOrderRepository _orderRepository;

    public MarkReadyForPickupHandler(
        IOrderRepository orderRepository)
    {
        _orderRepository = orderRepository;
    }

    public async Task<Result> Handle(
        MarkReadyForPickupCommand command,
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

        var result = order.MarkReadyForPickup(DateTimeOffset.UtcNow);
        if (result.IsFailure)
        {
            return result;
        }

        await _orderRepository.SaveChangesAsync(
            cancellationToken);

        return Result.Success();
    }
}
