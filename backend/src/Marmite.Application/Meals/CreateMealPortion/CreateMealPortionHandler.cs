using Marmite.Domain.Meals;
using Marmite.SharedKernel.Primitives;

namespace Marmite.Application.Meals.CreateMealPortion;

public sealed class CreateMealPortionHandler
{
    public Result<MealPortion> Handle(
        CreateMealPortionCommand command)
    {
        try
        {
            var portion = MealPortion.Create(
                command.MealPortionId,
                command.Offer);

            return Result<MealPortion>.Success(portion);
        }
        catch (ArgumentException exception)
        {
            return Result<MealPortion>.Failure(
                new Error(
                    "MealPortion.Invalid",
                    exception.Message));
        }
    }
}
