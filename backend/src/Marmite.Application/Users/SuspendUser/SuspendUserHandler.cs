using Marmite.Application.Users;
using Marmite.SharedKernel.Primitives;

namespace Marmite.Application.Users.SuspendUser;

public sealed class SuspendUserHandler
{
    private readonly IUserRepository _repository;

    public SuspendUserHandler(IUserRepository repository)
    {
        _repository = repository;
    }

    public async Task<Result> Handle(
        SuspendUserCommand command,
        CancellationToken cancellationToken)
    {
        var user = await _repository.GetByIdAsync(
            command.UserId,
            cancellationToken);

        if (user is null)
        {
            return Result.Failure(
                new Error(
                    "User.NotFound",
                    "User was not found."));
        }

        var result = user.Suspend();

        if (result.IsFailure)
        {
            return result;
        }

        await _repository.SaveChangesAsync(
            cancellationToken);

        return Result.Success();
    }
}
