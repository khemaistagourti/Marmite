using Marmite.Domain.Cooks;
using Marmite.Domain.Users;

namespace Marmite.Application.Auth;

public sealed record AuthUserView(
    Guid Id,
    string Email,
    string DisplayName,
    string Role,
    string Status,
    Guid? CookId,
    string? CookStatus);

public sealed record AuthSessionView(
    string AccessToken,
    DateTimeOffset ExpiresAt,
    AuthUserView User);

public static class AuthViewFactory
{
    public static AuthUserView ToView(User user, Cook? cook)
    {
        return new AuthUserView(
            user.Id.Value,
            user.Email,
            user.DisplayName,
            user.Role.ToString(),
            user.Status.ToString(),
            cook?.Id.Value,
            cook?.Status.ToString());
    }
}
