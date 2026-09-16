using Marmite.Domain.Users;

namespace Marmite.Application.Users.SuspendUser;

public sealed record SuspendUserCommand(UserId UserId);
