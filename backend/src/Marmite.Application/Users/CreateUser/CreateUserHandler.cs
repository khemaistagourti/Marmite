using Marmite.Application.Users;
using Marmite.Domain.Users;
using Marmite.SharedKernel.Primitives;

namespace Marmite.Application.Users.CreateUser;

public sealed class CreateUserHandler
{
    private readonly IUserRepository _repository;

    public CreateUserHandler(IUserRepository repository)
    {
        _repository = repository;
    }

    public async Task<Result<User>> Handle(
        CreateUserCommand command,
        CancellationToken cancellationToken)
    {
        if (command.UserId.IsEmpty)
        {
            return Result<User>.Failure(
                new Error(
                    "User.InvalidId",
                    "User id cannot be empty."));
        }

        var existingUser = await _repository.GetByIdAsync(
            command.UserId,
            cancellationToken);

        if (existingUser is not null)
        {
            return Result<User>.Failure(
                new Error(
                    "User.AlreadyExists",
                    "User already exists."));
        }

        var user = User.Create(command.UserId);

        await _repository.AddAsync(
            user,
            cancellationToken);

        await _repository.SaveChangesAsync(
            cancellationToken);

        return Result<User>.Success(user);
    }
}
