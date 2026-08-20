using Marmite.SharedKernel.Primitives;

namespace Marmite.Domain.Orders;

public sealed class Order
{
    private Order(OrderLine line)
    {
        Line = line;
        Status = OrderStatus.Pending;
    }

    public OrderLine Line { get; }

    public OrderStatus Status { get; private set; }

    public static Order Create(OrderLine line)
    {
        ArgumentNullException.ThrowIfNull(line);

        return new Order(line);
    }

    public Result Confirm()
    {
        if (Status != OrderStatus.Pending)
        {
            return Result.Failure(
                new Error(
                    "Order.InvalidStatus",
                    "Order cannot be confirmed in its current status."));
        }

        if (Line.AllocatedQuantity < Line.Quantity)
        {
            return Result.Failure(
                new Error(
                    "Order.LineNotFullyAllocated",
                    "Order cannot be confirmed because the order line is not fully allocated."));
        }

        Status = OrderStatus.Confirmed;

        return Result.Success();
    }
}
