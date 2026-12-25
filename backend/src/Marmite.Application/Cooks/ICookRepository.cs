using Marmite.Domain.Cooks;

namespace Marmite.Application.Cooks;

public interface ICookRepository
{
    Task<Cook?> GetByIdAsync(
        CookId id,
        CancellationToken cancellationToken);

    Task AddAsync(
        Cook cook,
        CancellationToken cancellationToken);

    Task SaveChangesAsync(
        CancellationToken cancellationToken);
}
