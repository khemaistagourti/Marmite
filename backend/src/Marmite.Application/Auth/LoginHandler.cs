using Marmite.Application.Abstractions;
using Marmite.Application.Cooks;
using Marmite.Application.Users;
using Marmite.Domain.Users;
using Marmite.SharedKernel.Primitives;

namespace Marmite.Application.Auth;

public sealed record LoginCommand(string Email, string Password);

public sealed class LoginHandler
{
    // Hachage factice pour que le temps de réponse ne révèle pas l'existence d'un compte.
    private readonly Lazy<string> _dummyHash;

    private readonly IUserQueries _userQueries;
    private readonly ICookQueries _cookQueries;
    private readonly IPasswordHasher _hasher;
    private readonly ITokenService _tokens;
    private readonly TimeProvider _time;

    public LoginHandler(
        IUserQueries userQueries,
        ICookQueries cookQueries,
        IPasswordHasher hasher,
        ITokenService tokens,
        TimeProvider time)
    {
        _userQueries = userQueries;
        _cookQueries = cookQueries;
        _hasher = hasher;
        _tokens = tokens;
        _time = time;
        _dummyHash = new Lazy<string>(() => hasher.Hash("not-a-real-password"));
    }

    public async Task<Result<AuthSessionView>> Handle(
        LoginCommand command,
        CancellationToken cancellationToken)
    {
        var user = await _userQueries.GetByEmailAsync(
            User.NormalizeEmail(command.Email),
            cancellationToken);

        var hash = user?.PasswordHash ?? _dummyHash.Value;
        var passwordOk = _hasher.Verify(hash, command.Password ?? string.Empty);

        if (user is null || !passwordOk)
        {
            return Result<AuthSessionView>.Failure(
                new Error(
                    "Auth.InvalidCredentials",
                    "Invalid e-mail or password."));
        }

        // BR-033 : un compte désactivé ne se connecte plus. Un compte suspendu peut
        // se connecter mais ne peut accomplir aucune opération protégée (BR-023).
        if (user.Status == UserStatus.Deactivated)
        {
            return Result<AuthSessionView>.Failure(
                new Error(
                    "Auth.AccountDeactivated",
                    "This account is deactivated."));
        }

        var cook = user.Role == Role.Cook
            ? await _cookQueries.GetByUserIdAsync(user.Id, cancellationToken)
            : null;

        var token = _tokens.Issue(user, _time.GetUtcNow());

        return Result<AuthSessionView>.Success(
            new AuthSessionView(
                token.Value,
                token.ExpiresAt,
                AuthViewFactory.ToView(user, cook)));
    }
}
