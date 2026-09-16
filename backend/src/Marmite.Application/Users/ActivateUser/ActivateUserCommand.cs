using Marmite.Domain.Users;

namespace Marmite.Application.Users.ActivateUser;

public sealed record ActivateUserCommand(
    UserId UserId);
