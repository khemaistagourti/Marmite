using Marmite.SharedKernel.Primitives;

namespace Marmite.Domain.Cooks;

public static class CookStatusTransitions
{
    public static Result CanTransition(
        CookStatus current,
        CookStatus next)
    {
        if (current == next)
        {
            return Result.Success();
        }

        return (current, next) switch
        {
            (CookStatus.PendingValidation, CookStatus.Active) => Result.Success(),
            (CookStatus.PendingValidation, CookStatus.Rejected) => Result.Success(),

            (CookStatus.Active, CookStatus.Suspended) => Result.Success(),
            (CookStatus.Active, CookStatus.Deactivated) => Result.Success(),

            (CookStatus.Suspended, CookStatus.Active) => Result.Success(),
            (CookStatus.Suspended, CookStatus.Deactivated) => Result.Success(),

            _ => Result.Failure(new Error(
                "Cook.InvalidStatusTransition",
                $"Transition from {current} to {next} is not allowed"))
        };
    }
}
