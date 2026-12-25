using Marmite.Application.Abstractions;
using Marmite.Application.Cooks;
using Marmite.Application.Users;
using Marmite.Domain.Cooks;
using Marmite.Domain.Users;
using Marmite.SharedKernel.Primitives;

namespace Marmite.Application.Auth;

public sealed record CookProfileInput(
    string BusinessName,
    ActivityType ActivityType,
    string Address,
    double Latitude,
    double Longitude,
    string? RegistrationNumber);

public sealed record RegisterCommand(
    string Email,
    string Password,
    string DisplayName,
    Role Role,
    CookProfileInput? Cook);

/// <summary>BR-031 : inscription d'un client ou d'un vendeur.</summary>
public sealed class RegisterHandler
{
    public const int MinPasswordLength = 8;
    public const int MaxPasswordLength = 128;

    private readonly IUserRepository _users;
    private readonly IUserQueries _userQueries;
    private readonly ICookRepository _cooks;
    private readonly IPasswordHasher _hasher;
    private readonly ITokenService _tokens;
    private readonly TimeProvider _time;

    public RegisterHandler(
        IUserRepository users,
        IUserQueries userQueries,
        ICookRepository cooks,
        IPasswordHasher hasher,
        ITokenService tokens,
        TimeProvider time)
    {
        _users = users;
        _userQueries = userQueries;
        _cooks = cooks;
        _hasher = hasher;
        _tokens = tokens;
        _time = time;
    }

    public async Task<Result<AuthSessionView>> Handle(
        RegisterCommand command,
        CancellationToken cancellationToken)
    {
        var email = User.NormalizeEmail(command.Email);

        if (!email.Contains('@') ||
            string.IsNullOrWhiteSpace(command.DisplayName))
        {
            return Fail("Auth.InvalidInput", "E-mail and display name are required.");
        }

        if (command.Password is null ||
            command.Password.Length < MinPasswordLength ||
            command.Password.Length > MaxPasswordLength)
        {
            return Fail("Auth.WeakPassword", $"The password must contain at least {MinPasswordLength} characters.");
        }

        // BR-031 : l'administrateur n'est jamais créé par l'inscription publique.
        if (command.Role is not (Role.Customer or Role.Cook))
        {
            return Fail("Auth.InvalidInput", "Only customers and cooks can register.");
        }

        if (command.Role == Role.Cook && command.Cook is null)
        {
            return Fail("Auth.CookDetailsRequired", "Business details are required for a cook.");
        }

        if (await _userQueries.GetByEmailAsync(email, cancellationToken) is not null)
        {
            return Fail("Auth.EmailAlreadyUsed", "This e-mail address is already used.");
        }

        var now = _time.GetUtcNow();

        User user;
        Cook? cook = null;

        try
        {
            user = User.Register(
                UserId.New(),
                email,
                command.DisplayName,
                _hasher.Hash(command.Password),
                command.Role,
                now);

            if (command.Role == Role.Cook)
            {
                var profile = command.Cook!;

                cook = Cook.Register(
                    CookId.New(),
                    user.Id,
                    profile.BusinessName,
                    profile.ActivityType,
                    profile.Address,
                    profile.Latitude,
                    profile.Longitude,
                    profile.RegistrationNumber,
                    now);
            }
        }
        catch (ArgumentException exception)
        {
            return Fail("Auth.InvalidInput", exception.Message);
        }

        await _users.AddAsync(user, cancellationToken);

        if (cook is not null)
        {
            await _cooks.AddAsync(cook, cancellationToken);
        }

        await _users.SaveChangesAsync(cancellationToken);

        var token = _tokens.Issue(user, now);

        return Result<AuthSessionView>.Success(
            new AuthSessionView(
                token.Value,
                token.ExpiresAt,
                AuthViewFactory.ToView(user, cook)));
    }

    private static Result<AuthSessionView> Fail(string code, string message)
        => Result<AuthSessionView>.Failure(new Error(code, message));
}
