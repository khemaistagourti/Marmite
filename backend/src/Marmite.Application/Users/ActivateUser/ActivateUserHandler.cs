using Marmite.Application.Users;
using Marmite.SharedKernel.Primitives;

namespace Marmite.Application.Users.ActivateUser;

public sealed class ActivateUserHandler
{
    private readonly IUserRepository _repository;

    public ActivateUserHandler(IUserRepository repository)
    {
        _repository = repository;
    }

    public async Task<Result> Handle(
        ActivateUserCommand command,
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

        var result = user.Activate();

        if (result.IsFailure)
        {
            return result;
        }

        await _repository.SaveChangesAsync(
            cancellationToken);

        return Result.Success();
    }
}
