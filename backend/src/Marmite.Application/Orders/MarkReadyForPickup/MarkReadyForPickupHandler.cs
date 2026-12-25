using Marmite.Application.Meals;
using Marmite.Domain.Orders;
using Marmite.SharedKernel.Primitives;

namespace Marmite.Application.Orders.MarkReadyForPickup;

public sealed class MarkReadyForPickupHandler
{
    private readonly IOrderRepository _orderRepository;
    private readonly IMealOfferRepository _mealOfferRepository;
    private readonly TimeProvider _time;

    public MarkReadyForPickupHandler(
        IOrderRepository orderRepository,
        IMealOfferRepository mealOfferRepository,
        TimeProvider? time = null)
    {
        _orderRepository = orderRepository;
        _mealOfferRepository = mealOfferRepository;
        _time = time ?? TimeProvider.System;
    }

    public async Task<Result> Handle(
        MarkReadyForPickupCommand command,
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

        // BR-250, BR-251, BR-254 : les exigences de remise critiques doivent être
        // satisfaites avant de passer à ReadyForPickup.
        var mealOffer = await _mealOfferRepository.GetByIdAsync(
            order!.Line.MealId,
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

        var now = _time.GetUtcNow();

        var result = order.MarkReadyForPickup(now);
        if (result.IsFailure)
        {
            return result;
        }

        order.AddEvent(
            OrderEventTypes.ReadyForPickup,
            now,
            command.Actor.DisplayName);

        await _orderRepository.SaveChangesAsync(
            cancellationToken);

        return Result.Success();
    }
}
