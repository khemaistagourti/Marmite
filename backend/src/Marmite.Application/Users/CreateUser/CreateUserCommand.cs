using Marmite.Domain.Users;

namespace Marmite.Application.Users.CreateUser;

public sealed record CreateUserCommand(
    UserId UserId);
