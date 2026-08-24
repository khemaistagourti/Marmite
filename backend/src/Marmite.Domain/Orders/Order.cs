using Marmite.SharedKernel.Primitives;

namespace Marmite.Domain.Orders;

public sealed class Order
{
    private Order()
    {
        Line = null!;
        PickupCode = null!;
    }

    private Order(OrderLine line)
    {
        Line = line;
        Status = OrderStatus.Pending;
        PickupCode = GeneratePickupCode();
    }

    public OrderLine Line { get; private set; }
    public string PickupCode { get; }
    public OrderStatus Status { get; private set; }

    public static Order Create(OrderLine line)
    {
        ArgumentNullException.ThrowIfNull(line);

        return new Order(line);
    }
    private static string GeneratePickupCode()
    {
        return Random.Shared
            .Next(100000, 1000000)
            .ToString();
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
    public Result MarkReadyForPickup()
    {
        if (Status != OrderStatus.Confirmed)
        {
            return Result.Failure(
                new Error(
                    "Order.InvalidStatus",
                    "Order can only be marked ready for pickup when it is confirmed."));
        }

        Status = OrderStatus.ReadyForPickup;

        return Result.Success();
    }
    public Result Complete(string pickupCode)
    {
        if (Status != OrderStatus.ReadyForPickup)
        {
            return Result.Failure(
                new Error(
                    "Order.InvalidStatus",
                    "Order can only be completed when it is ready for pickup."));
        }

        if (pickupCode != PickupCode)
        {
            return Result.Failure(
                new Error(
                    "Order.InvalidPickupCode",
                    "The pickup code is invalid."));
        }

        Status = OrderStatus.Completed;

        return Result.Success();
    }
    //public Result Complete()
    //{
    //    if (Status != OrderStatus.ReadyForPickup)
    //    {
    //        return Result.Failure(
    //            new Error(
    //                "Order.InvalidStatus",
    //                "Order can only be completed when it is ready for pickup."));
    //    }

    //    Status = OrderStatus.Completed;

    //    return Result.Success();
    //}
}
