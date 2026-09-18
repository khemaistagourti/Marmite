using Marmite.Application.Meals;
using Marmite.Application.Orders;
using Marmite.SharedKernel.Primitives;

namespace Marmite.Application.Orders.MarkReadyForPickup;

public sealed class MarkReadyForPickupHandler
{
    private readonly IOrderRepository _orderRepository;
    private readonly IMealOfferRepository _mealOfferRepository;

    public MarkReadyForPickupHandler(
        IOrderRepository orderRepository,
        IMealOfferRepository mealOfferRepository)
    {
        _orderRepository = orderRepository;
        _mealOfferRepository = mealOfferRepository;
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

        // BR-250, BR-251, BR-254: Verify meal offer has all necessary delivery requirements
        // before allowing transition to ReadyForPickup
        var mealOffer = await _mealOfferRepository.GetByIdAsync(
            order.Line.MealId,
            cancellationToken);

        if (mealOffer is null)
        {
            return Result.Failure(
                new Error(
                    "MealOffer.NotFound",
                    "Meal offer was not found."));
        }

        var missingSafetyRequirements = mealOffer.MissingSafetyRequirements();
        if (missingSafetyRequirements.Count > 0)
        {
            return Result.Failure(
                new Error(
                    "MealOffer.MissingSafetyRequirements",
                    "Meal offer cannot be marked ready for pickup because safety-critical requirements are missing."));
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
