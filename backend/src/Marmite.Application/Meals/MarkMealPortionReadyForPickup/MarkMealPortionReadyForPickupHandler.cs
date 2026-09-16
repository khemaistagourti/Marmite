using Marmite.SharedKernel.Primitives;

namespace Marmite.Application.Meals.MarkMealPortionReadyForPickup;

public sealed class MarkMealPortionReadyForPickupHandler
{
    public Result Handle(
        MarkMealPortionReadyForPickupCommand command)
    {
        return command.Portion.MarkReadyForPickup();
    }
}
