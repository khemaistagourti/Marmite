using Marmite.SharedKernel.Primitives;

namespace Marmite.Application.Meals.PickupMealPortion;

public sealed class PickupMealPortionHandler
{
    public Result Handle(
        PickupMealPortionCommand command)
    {
        return command.Portion.MarkPickedUp();
    }
}
