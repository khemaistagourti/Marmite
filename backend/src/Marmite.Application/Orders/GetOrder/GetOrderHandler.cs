using Marmite.Application.Orders;
using Marmite.SharedKernel.Primitives;

namespace Marmite.Application.Orders.GetOrder;

public sealed class GetOrderHandler
{
    private readonly IOrderRepository _orderRepository;

    public GetOrderHandler(
        IOrderRepository orderRepository)
    {
        _orderRepository = orderRepository;
    }

    public async Task<Result<OrderDetails>> Handle(
        GetOrderQuery query,
        CancellationToken cancellationToken)
    {
        var order = await _orderRepository.GetByPickupCodeAsync(
            query.PickupCode,
            cancellationToken);

        if (order is null)
        {
            return Result<OrderDetails>.Failure(
                new Error(
                    "Order.NotFound",
                    "Order was not found."));
        }

        return Result<OrderDetails>.Success(
            new OrderDetails(
                order.PickupCode,
                order.Status.ToString(),
                order.Line.Quantity,
                order.Line.AllocatedQuantity));
    }
}

public sealed record OrderDetails(
    string PickupCode,
    string Status,
    int Quantity,
    int AllocatedQuantity);
