using Marmite.Domain.Cooks;
using Marmite.Domain.Users;

namespace Marmite.Application.Cooks;

/// <summary>Requêtes de lecture sur les vendeurs.</summary>
public interface ICookQueries
{
    Task<Cook?> GetByUserIdAsync(
        UserId userId,
        CancellationToken cancellationToken);

    Task<IReadOnlyList<Cook>> ListAsync(
        CookStatus? status,
        CancellationToken cancellationToken);

    Task<IReadOnlyList<Cook>> GetManyAsync(
        IReadOnlyCollection<CookId> ids,
        CancellationToken cancellationToken);
}
