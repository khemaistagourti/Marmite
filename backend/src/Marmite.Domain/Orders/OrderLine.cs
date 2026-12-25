using Marmite.Domain.Meals;
using Marmite.SharedKernel.Primitives;

namespace Marmite.Domain.Orders;

public sealed class OrderLine
{
    private OrderLine(
        MealId mealId,
        int quantity)
    {
        MealId = mealId;
        Quantity = quantity;
        AllocatedQuantity = 0;
    }
    public Result Allocate(int quantity)
    {
        if (quantity <= 0)
        {
            return Result.Failure(
                new Error(
                    "OrderLine.InvalidAllocationQuantity",
                    "Allocation quantity must be greater than zero."));
        }

        if (AllocatedQuantity + quantity > Quantity)
        {
            return Result.Failure(
                new Error(
                    "OrderLine.AllocationExceedsQuantity",
                    "Allocated quantity cannot exceed requested quantity."));
        }

        AllocatedQuantity += quantity;

        return Result.Success();
    }
    public MealId MealId { get; }

    public int Quantity { get; }
    public int AllocatedQuantity { get; private set; }
    public bool IsFullyAllocated
    => AllocatedQuantity == Quantity;

    public static OrderLine Create(
        MealId mealId,
        int quantity)
    {
        if (mealId.IsEmpty)
        {
            throw new ArgumentException(
                "Meal id cannot be empty.",
                nameof(mealId));
        }

        if (quantity <= 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(quantity),
                "Quantity must be greater than zero.");
        }

        return new OrderLine(
            mealId,
            quantity);
    }
}
