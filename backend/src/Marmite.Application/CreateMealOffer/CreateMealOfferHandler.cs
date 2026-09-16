using Marmite.Domain.Meals;
using Marmite.SharedKernel.Primitives;

namespace Marmite.Application.Meals.CreateMealOffer;

public sealed class CreateMealOfferHandler
{
    private readonly IMealOfferRepository _mealOfferRepository;

    public CreateMealOfferHandler(
        IMealOfferRepository mealOfferRepository)
    {
        _mealOfferRepository = mealOfferRepository;
    }

    public async Task<Result> Handle(
        CreateMealOfferCommand command,
        CancellationToken cancellationToken)
    {
        MealOffer mealOffer;

        try
        {
            mealOffer = MealOffer.Create(
                command.MealOfferId,
                command.CookId,
                command.Type,
                command.AvailableQuantity,
                command.Price);
        }
        catch (ArgumentException exception)
        {
            return Result.Failure(
                new Error(
                    "MealOffer.Invalid",
                    exception.Message));
        }

        foreach (var container in command.Containers ?? Array.Empty<int>())
        {
            mealOffer.AddContainer((ServingContainerType)container);
        }

        await _mealOfferRepository.AddAsync(
            mealOffer,
            cancellationToken);

        await _mealOfferRepository.SaveChangesAsync(
            cancellationToken);

        return Result.Success();
    }
}
