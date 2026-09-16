using Marmite.Application.Users;
using Marmite.SharedKernel.Primitives;

namespace Marmite.Application.Users.DeactivateUser;

public sealed class DeactivateUserHandler
{
    private readonly IUserRepository _repository;

    public DeactivateUserHandler(IUserRepository repository)
    {
        _repository = repository;
    }

    public async Task<Result> Handle(
        DeactivateUserCommand command,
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

        var result = user.Deactivate();

        if (result.IsFailure)
        {
            return result;
        }

        await _repository.SaveChangesAsync(
            cancellationToken);

        return Result.Success();
    }
}
