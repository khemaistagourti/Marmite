using Marmite.Domain.Users;

namespace Marmite.Application.Users.DeactivateUser;

public sealed record DeactivateUserCommand(UserId UserId);
