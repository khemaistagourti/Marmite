using Marmite.SharedKernel.Primitives;

namespace Marmite.Domain.Users;

public static class UserStatusTransitions
{
    public static Result CanTransition(
        UserStatus current,
        UserStatus next)
    {
        var allowed = current switch
        {
            UserStatus.PendingVerification =>
                next is UserStatus.Active or UserStatus.Deactivated,

            UserStatus.Active =>
                next is UserStatus.Suspended or UserStatus.Deactivated,

            UserStatus.Suspended =>
                next is UserStatus.Active or UserStatus.Deactivated,

            UserStatus.Deactivated =>
                false,

            _ => false
        };

        if (!allowed)
        {
            return Result.Failure(
                new Error(
                    "User.InvalidStatusTransition",
                    $"User cannot transition from {current} to {next}."));
        }

        return Result.Success();
    }
}
