using Marmite.Application.Cooks;
using Marmite.Application.Users;
using Marmite.Domain.Users;
using Marmite.SharedKernel.Primitives;

namespace Marmite.Application.Auth;

public sealed class GetCurrentUserHandler
{
    private readonly IUserRepository _users;
    private readonly ICookQueries _cookQueries;

    public GetCurrentUserHandler(
        IUserRepository users,
        ICookQueries cookQueries)
    {
        _users = users;
        _cookQueries = cookQueries;
    }

    public async Task<Result<AuthUserView>> Handle(
        UserId userId,
        CancellationToken cancellationToken)
    {
        var user = await _users.GetByIdAsync(userId, cancellationToken);

        if (user is null)
        {
            return Result<AuthUserView>.Failure(
                new Error("Auth.Unauthorized", "Authentication is required."));
        }

        var cook = user.Role == Role.Cook
            ? await _cookQueries.GetByUserIdAsync(user.Id, cancellationToken)
            : null;

        return Result<AuthUserView>.Success(AuthViewFactory.ToView(user, cook));
    }
}
