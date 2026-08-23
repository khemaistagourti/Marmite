using Marmite.SharedKernel.Primitives;

namespace Marmite.Application.Meals.ReserveMealPortion;

public sealed class ReserveMealPortionHandler
{
    public Result Handle(ReserveMealPortionCommand command)
    {
        return command.Portion.Reserve();
    }
}