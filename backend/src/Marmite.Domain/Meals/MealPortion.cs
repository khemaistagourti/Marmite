using Marmite.SharedKernel.Primitives;

namespace Marmite.Domain.Meals;

public sealed class MealPortion
{
    private MealPortion()
    {
        Offer = null!;
    }
    private MealPortion(
        MealPortionId id,
        MealOffer offer)
    {
        Id = id;
        OfferId = offer.Id;
        Offer = offer;
        Status = MealPortionStatus.Available;
    }


    public MealPortionId Id { get; }

    public MealId OfferId { get; }

    public MealOffer Offer { get; }

    public MealPortionStatus Status { get; private set; }

    public static MealPortion Create(
        MealPortionId id,
        MealOffer offer)
    {
        ArgumentNullException.ThrowIfNull(offer);

        if (id.IsEmpty)
        {
            throw new ArgumentException(
                "Meal portion id cannot be empty.",
                nameof(id));
        }

        return new MealPortion(id, offer);
    }

    public Result Reserve()
    {
        if (Offer.MissingSafetyRequirements().Count > 0)
        {
            return Result.Failure(
                new Error(
                    "MealPortion.MissingSafetyRequirements",
                    "Meal portion cannot be reserved because safety requirements are missing."));
        }

        if (!MealPortionTransition.IsAllowed(
                Status,
                MealPortionStatus.Reserved))
        {
            return Result.Failure(
                new Error(
                    "MealPortion.InvalidTransition",
                    $"Transition from {Status} to {MealPortionStatus.Reserved} is not allowed."));
        }

        var quantityResult = Offer.ReserveQuantity();

        if (quantityResult.IsFailure)
        {
            return quantityResult;
        }

        Status = MealPortionStatus.Reserved;

        return Result.Success();
    }

    public Result MarkReadyForPickup()
        => ChangeStatus(MealPortionStatus.ReadyForPickup);

    public Result MarkPickedUp()
        => ChangeStatus(MealPortionStatus.PickedUp);

    public Result Expire()
        => ChangeStatus(MealPortionStatus.Expired);

    public Result Cancel()
    {
        if (!MealPortionTransition.IsAllowed(
                Status,
                MealPortionStatus.Cancelled))
        {
            return Result.Failure(
                new Error(
                    "MealPortion.InvalidTransition",
                    $"Transition from {Status} to {MealPortionStatus.Cancelled} is not allowed."));
        }

        if (Status == MealPortionStatus.Reserved)
        {
            var result = Offer.ReleaseQuantity(1);

            if (result.IsFailure)
            {
                return result;
            }
        }

        Status = MealPortionStatus.Cancelled;

        return Result.Success();
    }
    private Result ChangeStatus(MealPortionStatus nextStatus)
    {
        if (!MealPortionTransition.IsAllowed(Status, nextStatus))
        {
            return Result.Failure(
                new Error(
                    "MealPortion.InvalidTransition",
                    $"Transition from {Status} to {nextStatus} is not allowed."));
        }

        Status = nextStatus;

        return Result.Success();
    }
}
