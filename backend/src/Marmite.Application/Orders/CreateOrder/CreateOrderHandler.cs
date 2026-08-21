using Marmite.Application.Orders;
using Marmite.Domain.Orders;
using Marmite.SharedKernel.Primitives;

namespace Marmite.Application.Orders.CreateOrder;

public sealed class CreateOrderHandler
{
    private readonly IOrderRepository _orderRepository;

    public CreateOrderHandler(
        IOrderRepository orderRepository)
    {
        _orderRepository = orderRepository;
    }

    public async Task<Result<string>> Handle(
        CreateOrderCommand command,
        CancellationToken cancellationToken)
    {
        OrderLine line;

        try
        {
            line = OrderLine.Create(
                command.MealId,
                command.Quantity);
        }
        catch (ArgumentException exception)
        {
            return Result<string>.Failure(
                new Error(
                    "Order.InvalidLine",
                    exception.Message));
        }

        var order = Order.Create(line);

        await _orderRepository.AddAsync(
            order,
            cancellationToken);

        await _orderRepository.SaveChangesAsync(
            cancellationToken);

        return Result<string>.Success(order.PickupCode);
    }
}
