using Marmite.SharedKernel.Primitives;

namespace Marmite.Application.Meals.ReserveMealQuantity;

public sealed class ReserveMealQuantityHandler
{
    private readonly IMealOfferRepository _mealOfferRepository;

    public ReserveMealQuantityHandler(
        IMealOfferRepository mealOfferRepository)
    {
        _mealOfferRepository = mealOfferRepository;
    }

    public async Task<Result> Handle(
        ReserveMealQuantityCommand command,
        CancellationToken cancellationToken)
    {
        var mealOffer = await _mealOfferRepository.GetByIdAsync(
            command.MealOfferId,
            cancellationToken);

        if (mealOffer is null)
        {
            return Result.Failure(
                new Error(
                    "MealOffer.NotFound",
                    "Meal offer was not found."));
        }

        var result = mealOffer.ReserveQuantity(command.Quantity);

        if (result.IsFailure)
        {
            return result;
        }

        await _mealOfferRepository.SaveChangesAsync(
            cancellationToken);

        return Result.Success();
    }
}
