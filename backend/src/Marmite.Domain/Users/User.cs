using Marmite.SharedKernel.Primitives;

namespace Marmite.Domain.Users;

public sealed class User
{
    private User(
        UserId id,
        UserStatus status)
    {
        Id = id;
        Status = status;
        Email = string.Empty;
        DisplayName = string.Empty;
        PasswordHash = string.Empty;
        Role = Role.Customer;
        CreatedAt = DateTimeOffset.UtcNow;
    }

    public UserId Id { get; }

    /// <summary>Adresse e-mail normalisée (minuscules, sans espaces), unique (BR-031).</summary>
    public string Email { get; private set; }

    public string DisplayName { get; private set; }

    /// <summary>Condensé salé du mot de passe (BR-032). Jamais le mot de passe.</summary>
    public string PasswordHash { get; private set; }

    public Role Role { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public UserStatus Status { get; private set; }

    public static User Create(UserId id)
    {
        if (id.IsEmpty)
        {
            throw new ArgumentException(
                "User id cannot be empty.",
                nameof(id));
        }

        return new User(
            id,
            UserStatus.PendingVerification);
    }

    public static string NormalizeEmail(string email)
        => (email ?? string.Empty).Trim().ToLowerInvariant();

    /// <summary>
    /// Inscrit un compte. En v1, un compte inscrit est actif (BR-031).
    /// </summary>
    public static User Register(
        UserId id,
        string email,
        string displayName,
        string passwordHash,
        Role role,
        DateTimeOffset createdAt)
    {
        var normalized = NormalizeEmail(email);

        if (normalized.Length == 0 || !normalized.Contains('@'))
        {
            throw new ArgumentException(
                "A valid e-mail is required.",
                nameof(email));
        }

        if (string.IsNullOrWhiteSpace(displayName))
        {
            throw new ArgumentException(
                "Display name is required.",
                nameof(displayName));
        }

        if (string.IsNullOrWhiteSpace(passwordHash))
        {
            throw new ArgumentException(
                "Password hash is required.",
                nameof(passwordHash));
        }

        if (!Enum.IsDefined(role))
        {
            throw new ArgumentException(
                "Unknown role.",
                nameof(role));
        }

        var user = new User(id.IsEmpty ? throw new ArgumentException("User id cannot be empty.", nameof(id)) : id, UserStatus.Active)
        {
            Email = normalized,
            DisplayName = displayName.Trim(),
            PasswordHash = passwordHash,
            Role = role,
            CreatedAt = createdAt
        };

        return user;
    }

    /// <summary>Seul un compte actif peut agir (BR-023, BR-033).</summary>
    public bool IsActive => Status == UserStatus.Active;

    public Result Activate()
    {
        return ChangeStatus(UserStatus.Active);
    }

    public Result Suspend()
    {
        return ChangeStatus(UserStatus.Suspended);
    }

    public Result Deactivate()
    {
        return ChangeStatus(UserStatus.Deactivated);
    }

    private Result ChangeStatus(UserStatus nextStatus)
    {
        var result = UserStatusTransitions.CanTransition(
            Status,
            nextStatus);

        if (result.IsFailure)
        {
            return result;
        }

        Status = nextStatus;

        return Result.Success();
    }
}
