using Marmite.SharedKernel.Primitives;

namespace Marmite.Domain.Cooks;

public sealed class Cook
{
    private Cook(
        CookId id,
        CookStatus status)
    {
        Id = id;
        Status = status;
    }

    public CookId Id { get; }

    public CookStatus Status { get; private set; }

    public static Cook Create(CookId id)
    {
        if (id.IsEmpty)
        {
            throw new ArgumentException(
                "Cook id cannot be empty.",
                nameof(id));
        }

        return new Cook(
            id,
            CookStatus.PendingValidation);
    }

    public Result Activate()
    {
        return ChangeStatus(CookStatus.Active);
    }

    public Result Suspend()
    {
        return ChangeStatus(CookStatus.Suspended);
    }

    public Result Reject()
    {
        return ChangeStatus(CookStatus.Rejected);
    }

    public Result Deactivate()
    {
        return ChangeStatus(CookStatus.Deactivated);
    }

    private Result ChangeStatus(CookStatus nextStatus)
    {
        var result = CookStatusTransitions.CanTransition(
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
