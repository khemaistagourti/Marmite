using Marmite.Application.Abstractions;
using Marmite.Application.Users;
using Marmite.Domain.Users;

namespace Marmite.Application.Seeding;

/// <summary>
/// BR-031 : l'administrateur est créé par configuration, jamais par l'inscription.
/// </summary>
public sealed class EnsureAdminHandler
{
    private readonly IUserRepository _users;
    private readonly IUserQueries _queries;
    private readonly IPasswordHasher _hasher;
    private readonly TimeProvider _time;

    public EnsureAdminHandler(
        IUserRepository users,
        IUserQueries queries,
        IPasswordHasher hasher,
        TimeProvider? time = null)
    {
        _users = users;
        _queries = queries;
        _hasher = hasher;
        _time = time ?? TimeProvider.System;
    }

    /// <returns>true si le compte a été créé.</returns>
    public async Task<bool> Handle(
        string email,
        string password,
        string displayName,
        CancellationToken cancellationToken)
    {
        var normalized = User.NormalizeEmail(email);

        if (normalized.Length == 0 || string.IsNullOrEmpty(password))
        {
            return false;
        }

        if (await _queries.GetByEmailAsync(normalized, cancellationToken) is not null)
        {
            return false;
        }

        var admin = User.Register(
            UserId.New(),
            normalized,
            string.IsNullOrWhiteSpace(displayName) ? "Administrateur" : displayName,
            _hasher.Hash(password),
            Role.Admin,
            _time.GetUtcNow());

        await _users.AddAsync(admin, cancellationToken);
        await _users.SaveChangesAsync(cancellationToken);

        return true;
    }
}
