using Marmite.Domain.Users;

namespace Marmite.Application.Users;

/// <summary>Requêtes de lecture sur les comptes.</summary>
public interface IUserQueries
{
    Task<User?> GetByEmailAsync(
        string normalizedEmail,
        CancellationToken cancellationToken);

    Task<IReadOnlyList<User>> ListAsync(
        UserStatus? status,
        CancellationToken cancellationToken);

    Task<IReadOnlyList<User>> GetManyAsync(
        IReadOnlyCollection<UserId> ids,
        CancellationToken cancellationToken);
}
