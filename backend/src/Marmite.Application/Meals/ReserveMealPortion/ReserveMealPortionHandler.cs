using Marmite.Application.Cooks;
using Marmite.SharedKernel.Primitives;

namespace Marmite.Application.Meals.ReserveMealPortion;

public sealed class ReserveMealPortionHandler
{
    private readonly ICookRepository _cookRepository;

    public ReserveMealPortionHandler(ICookRepository cookRepository)
    {
        _cookRepository = cookRepository;
    }

    public async Task<Result> Handle(
        ReserveMealPortionCommand command,
        CancellationToken cancellationToken)
    {
        var cook = await _cookRepository.GetByIdAsync(
            command.Portion.Offer.CookId,
            cancellationToken);

        if (cook is null)
        {
            return Result.Failure(
                new Error(
                    "Cook.NotFound",
                    "Cook was not found."));
        }

        if (cook.Status == Marmite.Domain.Cooks.CookStatus.Suspended)
        {
            return Result.Failure(
                new Error(
                    "MealOffer.SuspendedCook",
                    "A meal offer from a suspended cook cannot receive new reservations."));
        }

        return command.Portion.Reserve();
    }
}
