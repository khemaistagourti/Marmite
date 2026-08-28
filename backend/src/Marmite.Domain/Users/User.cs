using Marmite.SharedKernel.Primitives;

namespace Marmite.Domain.Users;

public sealed class User
{
    private User(
        UserId id,
        UserStatus status)
    {
        Id = id;
        Status = status;
    }

    public UserId Id { get; }

    public UserStatus Status { get; private set; }

    public static User Create(UserId id)
    {
        if (id.IsEmpty)
        {
            throw new ArgumentException(
                "User id cannot be empty.",
                nameof(id));
        }

        return new User(
            id,
            UserStatus.PendingVerification);
    }

    public Result Activate()
    {
        return ChangeStatus(UserStatus.Active);
    }

    public Result Suspend()
    {
        return ChangeStatus(UserStatus.Suspended);
    }

    public Result Deactivate()
    {
        return ChangeStatus(UserStatus.Deactivated);
    }

    private Result ChangeStatus(UserStatus nextStatus)
    {
        var result = UserStatusTransitions.CanTransition(
            Status,
            nextStatus);

        if (result.IsFailure)
        {
            return result;
        }

        Status = nextStatus;

        return Result.Success();
    }
}
